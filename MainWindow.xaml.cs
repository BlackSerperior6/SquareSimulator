using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SquareSimulator
{
    public partial class MainWindow : Window
    {
        private SimulationConfig _config;
        private List<RadiusResult> _allResults = new List<RadiusResult>();

        public MainWindow()
        {
            InitializeComponent();
            SizeChanged += (s, e) => { UpdateCharts(); };
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                StartButton.IsEnabled = false;
                _config = new SimulationConfig
                {
                    StartRadius = double.Parse(StartRadiusBox.Text),
                    RadiusStep = double.Parse(RadiusStepBox.Text),
                    Iterations = int.Parse(IterationsBox.Text),
                    SimulationsPerRadius = int.Parse(SimulationsBox.Text)
                };

                _allResults.Clear();
                SimulationCanvas.Children.Clear();
                ChartCanvas1.Children.Clear();
                ChartCanvas2.Children.Clear();

                await RunAllSimulations();

                StartButton.IsEnabled = true;
                MessageBox.Show($"Все симуляции завершены! Всего радиусов: {_config.Iterations}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка ввода данных: {ex.Message}");
                StartButton.IsEnabled = true;
            }
        }

        private async Task RunAllSimulations()
        {
            var results = new List<RadiusResult>();

            for (int i = 0; i < _config.Iterations; i++)
            {
                double currentRadius = _config.StartRadius + i * _config.RadiusStep;
                var radiusResult = new RadiusResult { Radius = currentRadius };

                double totalChance = 0;

                for (int sim = 0; sim < _config.SimulationsPerRadius; sim++)
                {
                    var simulation = new PercolationSimulation(400, currentRadius);
                    var result = await simulation.RunUntilBreak(sim + 1, _config.SimulationsPerRadius, this);

                    radiusResult.BreakChances.Add(result.BreakChance);
                    totalChance += result.BreakChance;

                    await Task.Delay(50);
                }

                radiusResult.AverageChance = totalChance / _config.SimulationsPerRadius;
                results.Add(radiusResult);
                _allResults.Add(radiusResult);

                UpdateCharts();
            }
        }

        private void UpdateCharts()
        {
            Dispatcher.Invoke(() =>
            {
                if (_allResults.Count == 0) return;

                var radii = _allResults.Select(r => r.Radius).ToList();
                var avgChances = _allResults.Select(r => r.AverageChance).ToList();
                var cumulativeAvgs = new List<double>();

                double sum = 0;
                for (int i = 0; i < _allResults.Count; i++)
                {
                    sum += _allResults[i].AverageChance;
                    cumulativeAvgs.Add(sum / (i + 1));
                }

                DrawChart(radii, avgChances, "Зависимость шанса от радиуса", ChartCanvas1);
                DrawChart(radii, cumulativeAvgs, "Накопленное среднее шанса", ChartCanvas2);
            });
        }

        private void DrawChart(List<double> xValues, List<double> yValues, string title, Canvas canvas)
        {
            canvas.Children.Clear();

            if (xValues.Count == 0) return;

            double width = canvas.ActualWidth > 0 ? canvas.ActualWidth : 400;
            double height = canvas.ActualHeight > 0 ? canvas.ActualHeight : 300;

            double margin = 40;
            double chartWidth = width - 2 * margin;
            double chartHeight = height - 2 * margin;

            if (chartWidth <= 0 || chartHeight <= 0) return;

            double maxX = xValues.Max();
            double minX = xValues.Min();
            double maxY = Math.Max(1, yValues.Max() * 1.1);
            double minY = 0;

            // Рисуем оси
            var xAxis = new Line { X1 = margin, Y1 = height - margin, X2 = width - margin, Y2 = height - margin, Stroke = Brushes.Black, StrokeThickness = 2 };
            var yAxis = new Line { X1 = margin, Y1 = margin, X2 = margin, Y2 = height - margin, Stroke = Brushes.Black, StrokeThickness = 2 };
            canvas.Children.Add(xAxis);
            canvas.Children.Add(yAxis);

            // Подписи осей
            var xLabel = new TextBlock { Text = "Радиус", FontSize = 10 };
            Canvas.SetLeft(xLabel, width - margin - 30);
            Canvas.SetTop(xLabel, height - margin + 5);
            canvas.Children.Add(xLabel);

            var yLabel = new TextBlock { Text = "Шанс", FontSize = 10, RenderTransform = new RotateTransform(-90) };
            Canvas.SetLeft(yLabel, 5);
            Canvas.SetTop(yLabel, margin - 20);
            canvas.Children.Add(yLabel);

            // Рисуем линии сетки и метки
            for (int i = 0; i <= 5; i++)
            {
                double y = height - margin - (i / 5.0) * chartHeight;
                var gridLine = new Line { X1 = margin, Y1 = y, X2 = width - margin, Y2 = y, Stroke = Brushes.LightGray, StrokeThickness = 0.5 };
                canvas.Children.Add(gridLine);

                double value = minY + (i / 5.0) * (maxY - minY);
                var label = new TextBlock { Text = value.ToString("F2"), FontSize = 8 };
                Canvas.SetLeft(label, margin - 25);
                Canvas.SetTop(label, y - 5);
                canvas.Children.Add(label);
            }

            // Рисуем точки и линии
            for (int i = 0; i < xValues.Count - 1; i++)
            {
                double x1 = margin + (xValues[i] - minX) / (maxX - minX) * chartWidth;
                double y1 = height - margin - (yValues[i] - minY) / (maxY - minY) * chartHeight;
                double x2 = margin + (xValues[i + 1] - minX) / (maxX - minX) * chartWidth;
                double y2 = height - margin - (yValues[i + 1] - minY) / (maxY - minY) * chartHeight;

                var line = new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = Brushes.Blue, StrokeThickness = 2 };
                canvas.Children.Add(line);
            }

            // Рисуем маркеры точек
            for (int i = 0; i < xValues.Count; i++)
            {
                double x = margin + (xValues[i] - minX) / (maxX - minX) * chartWidth;
                double y = height - margin - (yValues[i] - minY) / (maxY - minY) * chartHeight;

                var ellipse = new Ellipse { Width = 6, Height = 6, Fill = Brushes.Red };
                Canvas.SetLeft(ellipse, x - 3);
                Canvas.SetTop(ellipse, y - 3);
                canvas.Children.Add(ellipse);
            }

            // Добавляем заголовок
            var titleText = new TextBlock { Text = title, FontSize = 12, FontWeight = FontWeights.Bold };
            Canvas.SetLeft(titleText, width / 2 - 100);
            Canvas.SetTop(titleText, 5);
            canvas.Children.Add(titleText);
        }

        public void DrawSimulation(double squareSize, double holeRadius, List<Circle> holes, bool isBroken, int simNumber, int totalSims, List<Circle> chainHoles)
        {
            Dispatcher.Invoke(() =>
            {
                SimulationCanvas.Children.Clear();

                double offsetX = 10;
                double offsetY = 10;

                // Рисуем квадрат
                var square = new System.Windows.Shapes.Rectangle
                {
                    Width = squareSize,
                    Height = squareSize,
                    Stroke = Brushes.Black,
                    StrokeThickness = 3,
                    Fill = Brushes.White
                };
                Canvas.SetLeft(square, offsetX);
                Canvas.SetTop(square, offsetY);
                SimulationCanvas.Children.Add(square);

                // Рисуем дырки (окружности)
                foreach (var hole in holes)
                {
                    var circle = new Ellipse
                    {
                        Width = hole.Radius * 2,
                        Height = hole.Radius * 2,
                        Fill = chainHoles != null && chainHoles.Contains(hole) ? Brushes.Red : Brushes.LightGray,
                        Stroke = Brushes.Black,
                        StrokeThickness = 1
                    };

                    Canvas.SetLeft(circle, offsetX + hole.X - hole.Radius);
                    Canvas.SetTop(circle, offsetY + hole.Y - hole.Radius);
                    SimulationCanvas.Children.Add(circle);
                }

                // Рисуем стены для наглядности
                var leftWall = new Line { X1 = offsetX, Y1 = offsetY, X2 = offsetX, Y2 = offsetY + squareSize, Stroke = Brushes.Green, StrokeThickness = 3, StrokeDashArray = new DoubleCollection { 5, 5 } };
                var rightWall = new Line { X1 = offsetX + squareSize, Y1 = offsetY, X2 = offsetX + squareSize, Y2 = offsetY + squareSize, Stroke = Brushes.Green, StrokeThickness = 3, StrokeDashArray = new DoubleCollection { 5, 5 } };
                SimulationCanvas.Children.Add(leftWall);
                SimulationCanvas.Children.Add(rightWall);

                // Отображаем статус
                StatusText.Text = $"Симуляция {simNumber}/{totalSims} | Радиус: {holeRadius:F1} | Дырок: {holes.Count} | {(isBroken ? "ТРЕСНУЛ!" : "В процессе...")}";

                if (isBroken)
                {
                    var breakText = new TextBlock
                    {
                        Text = $"КВАДРАТ ТРЕСНУЛ!\nШанс: {(chainHoles != null ? (double)chainHoles.Count / holes.Count : 0):F2}",
                        FontSize = 14,
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.Red,
                        Background = Brushes.Yellow,
                        Padding = new Thickness(5),
                        TextAlignment = TextAlignment.Center
                    };
                    Canvas.SetLeft(breakText, offsetX + squareSize / 2 - 80);
                    Canvas.SetTop(breakText, offsetY + squareSize / 2 - 30);
                    SimulationCanvas.Children.Add(breakText);
                }
            });
        }
    }

    public class SimulationConfig
    {
        public double StartRadius { get; set; }
        public double RadiusStep { get; set; }
        public int Iterations { get; set; }
        public int SimulationsPerRadius { get; set; }
    }

    public class RadiusResult
    {
        public double Radius { get; set; }
        public List<double> BreakChances { get; set; } = new List<double>();
        public double AverageChance { get; set; }
    }

    public class SimulationResult
    {
        public double BreakChance { get; set; }
        public List<Circle> Holes { get; set; }
        public List<Circle> ChainHoles { get; set; }
    }

    public class Circle
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Radius { get; set; }

        public override bool Equals(object obj)
        {
            return obj is Circle other && X == other.X && Y == other.Y && Radius == other.Radius;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y, Radius);
        }
    }

    public class PercolationSimulation
    {
        private double _squareSize;
        private double _holeRadius;
        private Random _random = new Random();
        private List<Circle> _holes = new List<Circle>();

        public PercolationSimulation(double squareSize, double holeRadius)
        {
            _squareSize = squareSize;
            _holeRadius = holeRadius;
        }

        public async Task<SimulationResult> RunUntilBreak(int simNumber, int totalSims, MainWindow window)
        {
            _holes.Clear();
            bool isBroken = false;
            List<Circle> chainHoles = null;

            while (!isBroken)
            {
                AddRandomHole();
                isBroken = CheckPercolation(out chainHoles);

                window.DrawSimulation(_squareSize, _holeRadius, _holes, isBroken, simNumber, totalSims, chainHoles);

                await Task.Delay(30);
            }

            double breakChance = chainHoles.Count / (double)_holes.Count;

            return new SimulationResult
            {
                BreakChance = breakChance,
                Holes = _holes,
                ChainHoles = chainHoles
            };
        }

        private void AddRandomHole()
        {
            Circle newHole;
            bool overlapping;
            int attempts = 0;

            do
            {
                overlapping = false;

                newHole = new Circle
                {
                    //X = _random.NextDouble() * (_squareSize - 2 * _holeRadius) + _holeRadius,
                    //Y = _random.NextDouble() * (_squareSize - 2 * _holeRadius) + _holeRadius,
                    X = _random.Next(0, 398),
                    Y = _random.Next(0, 398),
                    Radius = _holeRadius
                };

                foreach (var hole in _holes)
                {
                    double distance = Math.Sqrt(Math.Pow(newHole.X - hole.X, 2) + Math.Pow(newHole.Y - hole.Y, 2));

                    if (distance < _holeRadius * 2)
                    {
                        overlapping = true;
                        break;
                    }
                }

                attempts++;

                if (attempts > 1000)
                {
                    // Если слишком много попыток, размещаем в любом месте
                    //newHole.X = _random.NextDouble() * (_squareSize - 2 * _holeRadius) + _holeRadius;
                    //newHole.Y = _random.NextDouble() * (_squareSize - 2 * _holeRadius) + _holeRadius;
                    newHole.X = _random.Next(0, 398);
                    newHole.Y = _random.Next(0, 398);
                    break;
                }
            } 
            while (overlapping);

            _holes.Add(newHole);
        }

        private bool CheckPercolation(out List<Circle> chain)
        {
            chain = new List<Circle>();

            if (_holes.Count == 0) 
                return false;

            var visited = new HashSet<Circle>();
            var queue = new Queue<Circle>();
            var parent = new Dictionary<Circle, Circle>();

            // Начинаем с дырок, касающихся левой стены
            foreach (var hole in _holes)
            {
                if (hole.X - _holeRadius <= 0)
                {
                    queue.Enqueue(hole);
                    visited.Add(hole);
                    parent[hole] = null;
                }
            }

            Circle endHole = null;

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                // Проверяем, достигли ли правой стены
                if (current.X + _holeRadius >= 398)
                {
                    endHole = current;
                    break;
                }

                foreach (var neighbor in _holes)
                {
                    if (!visited.Contains(neighbor))
                    {
                        double distance = Math.Sqrt(Math.Pow(current.X - neighbor.X, 2) + Math.Pow(current.Y - neighbor.Y, 2));

                        if (distance <= _holeRadius * 2)
                        {
                            queue.Enqueue(neighbor);
                            visited.Add(neighbor);
                            parent[neighbor] = current;
                        }
                    }
                }
            }

            if (endHole != null)
            {
                var current = endHole;
                while (current != null)
                {
                    chain.Add(current);
                    current = parent[current];
                }
                chain.Reverse();
                return true;
            }

            return false;
        }
    }
}