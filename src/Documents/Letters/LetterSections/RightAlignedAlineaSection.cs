using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Toarnbeike.AppLibrary.Letters.LetterSections;

internal sealed class RightAlignedAlineaSection(string alinea) : ILetterSection
{
    public void Compose(IContainer container)
    {
        container.Column(column => column.Item()
                .PaddingBottom(15)
                .AlignRight()
                .Text(alinea));
    }
}
