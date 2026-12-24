using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Toarnbeike.AppLibrary.Letters.LetterSections;

internal class AlineaSection(params string[] alinea) : ILetterSection
{
    public void Compose(IContainer container)
    {
        container.Column(column =>
        {
            foreach (var text in alinea)
            {
                column.Item()
                    .PaddingBottom(15)
                    .Text(text);
            }
        });
    }
}