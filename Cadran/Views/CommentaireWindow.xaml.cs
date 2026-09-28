using System.Windows;
using Cadran.Markdown;

namespace Cadran.Views;

public partial class CommentaireWindow : Window
{
    private readonly Action<string?> _surEnregistrer;

    public CommentaireWindow(string titreTache, string? commentaireInitial, bool demarrerEnEdition, Action<string?> surEnregistrer)
    {
        InitializeComponent();
        _surEnregistrer = surEnregistrer;

        TitreTextBlock.Text = $"Commentaire — {titreTache}";
        TexteEdition.Text = commentaireInitial ?? string.Empty;

        if (demarrerEnEdition)
        {
            BasculerEnEdition();
        }
        else
        {
            BasculerEnApercu();
        }
    }

    private void BasculerEnApercu_Click(object sender, RoutedEventArgs e) => BasculerEnApercu();

    private void BasculerEnEdition_Click(object sender, RoutedEventArgs e) => BasculerEnEdition();

    private void BasculerEnApercu()
    {
        Enregistrer();
        ApercuViewer.Document = MarkdownRenderer.Convertir(TexteEdition.Text);
        ApercuViewer.Visibility = Visibility.Visible;
        TexteEdition.Visibility = Visibility.Collapsed;
    }

    private void BasculerEnEdition()
    {
        TexteEdition.Visibility = Visibility.Visible;
        ApercuViewer.Visibility = Visibility.Collapsed;
        TexteEdition.Focus();
    }

    private void TexteEdition_LostFocus(object sender, RoutedEventArgs e) => Enregistrer();

    private void Enregistrer()
    {
        var valeur = string.IsNullOrWhiteSpace(TexteEdition.Text) ? null : TexteEdition.Text;
        _surEnregistrer(valeur);
    }

    private void Fermer_Click(object sender, RoutedEventArgs e)
    {
        Enregistrer();
        Close();
    }
}
