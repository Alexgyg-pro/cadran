using System.Windows;
using System.Windows.Controls;

namespace Cadran.Views;

public partial class ToDoListView : UserControl
{
    public ToDoListView()
    {
        InitializeComponent();
    }

    private void BoutonCorbeille_Click(object sender, RoutedEventArgs e)
    {
        new CorbeilleWindow { DataContext = DataContext, Owner = Window.GetWindow(this) }.Show();
    }
}
