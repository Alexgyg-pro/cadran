using System.Windows;
using Cadran.Views;

namespace Cadran;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void BoutonAide_Click(object sender, RoutedEventArgs e)
    {
        new AideWindow { Owner = this }.Show();
    }
}
