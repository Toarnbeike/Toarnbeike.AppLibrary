using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Toarnbeike.AppLibrary.Letters.LetterSections;

internal sealed class TitleSection(string title) : ILetterSection
{
    public void Compose(IContainer container)
    {
        container.Column(column => column.Item()
                .PaddingTop(10)
                .PaddingBottom(55)
                .Text(title)
                    .FontSize(18)
                    .Bold()
                    .AlignCenter());
    }
}