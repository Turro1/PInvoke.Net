using System.Windows;
using System.Windows.Controls;

namespace PInvokeWpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        GenerateRandomControls();
    }

    private void GenerateRandomControls()
    {
        var rng = new Random();
        int count = rng.Next(5, 16); // от 5 до 15 элементов

        int btnCount = 0, txtCount = 0, chkCount = 0, lblCount = 0, rbCount = 0;

        for (int i = 0; i < count; i++)
        {
            int type = rng.Next(5);
            UIElement control = type switch
            {
                0 => new Button
                {
                    Content = $"Кнопка #{++btnCount}",
                    Margin = new Thickness(0, 3, 0, 3),
                    Padding = new Thickness(10, 5, 10, 5)
                },
                1 => new TextBox
                {
                    Text = $"Поле ввода #{++txtCount}",
                    Margin = new Thickness(0, 3, 0, 3),
                    Padding = new Thickness(5)
                },
                2 => new CheckBox
                {
                    Content = $"Флажок #{++chkCount}",
                    Margin = new Thickness(0, 3, 0, 3),
                    IsChecked = rng.Next(2) == 1
                },
                3 => new Label
                {
                    Content = $"Метка #{++lblCount}",
                    Margin = new Thickness(0, 3, 0, 3)
                },
                _ => new RadioButton
                {
                    Content = $"Переключатель #{++rbCount}",
                    Margin = new Thickness(0, 3, 0, 3),
                    IsChecked = rbCount == 1
                }
            };

            RootPanel.Children.Add(control);
        }

        Title = $"PInvokeWPF — Тестовое окно ({count} элементов)";
    }
}
