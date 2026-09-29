using System.Windows;
using System.Windows.Controls;

namespace Cadran.Views;

public partial class ToDoListView : UserControl
{
    public ToDoListView()
    {
        InitializeComponent();
    }

    private void BoutonArchive_Click(object sender, RoutedEventArgs e)
    {
        new ArchiveWindow { DataContext = DataContext, Owner = Window.GetWindow(this) }.Show();
    }
}
