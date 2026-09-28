using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Cadran.Markdown;

/// <summary>
/// Rendu markdown minimal (titres #/##/###, **gras**, *italique*/_italique_, listes à
/// puces) vers un FlowDocument WPF. Ne vise pas l'exhaustivité de CommonMark — suffisant
/// pour mettre en forme un commentaire de tâche.
/// </summary>
public static class MarkdownRenderer
{
    private static readonly Regex Titre = new(@"^(#{1,3})\s+(.*)$");
    private static readonly Regex Puce = new(@"^[-*]\s+(.*)$");
    private static readonly Regex Inline = new(@"\*\*(.+?)\*\*|\*(.+?)\*|_(.+?)_");

    public static FlowDocument Convertir(string? markdown)
    {
        var document = new FlowDocument { FontSize = 14 };

        if (string.IsNullOrWhiteSpace(markdown))
        {
            document.Blocks.Add(new Paragraph(new Run("(Aucun commentaire)"))
            {
                FontStyle = FontStyles.Italic,
                Foreground = Brushes.Gray
            });
            return document;
        }

        var lignes = markdown.Replace("\r\n", "\n").Split('\n');
        var paragrapheCourant = new List<string>();

        void ViderParagrapheCourant()
        {
            if (paragrapheCourant.Count == 0)
            {
                return;
            }

            var paragraphe = new Paragraph();
            AjouterInline(paragraphe, string.Join(" ", paragrapheCourant));
            document.Blocks.Add(paragraphe);
            paragrapheCourant.Clear();
        }

        foreach (var ligneBrute in lignes)
        {
            var ligne = ligneBrute.TrimEnd();

            if (string.IsNullOrWhiteSpace(ligne))
            {
                ViderParagrapheCourant();
                continue;
            }

            var matchTitre = Titre.Match(ligne);
            if (matchTitre.Success)
            {
                ViderParagrapheCourant();
                var niveau = matchTitre.Groups[1].Value.Length;
                var paragrapheTitre = new Paragraph
                {
                    FontWeight = FontWeights.Bold,
                    FontSize = niveau == 1 ? 20 : niveau == 2 ? 17 : 15,
                    Margin = new Thickness(0, 10, 0, 4)
                };
                AjouterInline(paragrapheTitre, matchTitre.Groups[2].Value);
                document.Blocks.Add(paragrapheTitre);
                continue;
            }

            var matchPuce = Puce.Match(ligne);
            if (matchPuce.Success)
            {
                ViderParagrapheCourant();
                var paragraphePuce = new Paragraph { Margin = new Thickness(16, 0, 0, 4) };
                paragraphePuce.Inlines.Add(new Run("• "));
                AjouterInline(paragraphePuce, matchPuce.Groups[1].Value);
                document.Blocks.Add(paragraphePuce);
                continue;
            }

            paragrapheCourant.Add(ligne);
        }

        ViderParagrapheCourant();
        return document;
    }

    private static void AjouterInline(Paragraph paragraphe, string texte)
    {
        var position = 0;

        foreach (Match m in Inline.Matches(texte))
        {
            if (m.Index > position)
            {
                paragraphe.Inlines.Add(new Run(texte[position..m.Index]));
            }

            if (m.Groups[1].Success)
            {
                paragraphe.Inlines.Add(new Run(m.Groups[1].Value) { FontWeight = FontWeights.Bold });
            }
            else
            {
                var contenu = m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value;
                paragraphe.Inlines.Add(new Run(contenu) { FontStyle = FontStyles.Italic });
            }

            position = m.Index + m.Length;
        }

        if (position < texte.Length)
        {
            paragraphe.Inlines.Add(new Run(texte[position..]));
        }
    }
}
