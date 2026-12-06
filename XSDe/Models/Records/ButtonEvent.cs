using XSDe.Models.Enums;

namespace XSDe.Models.Records
{
    public record ButtonEvent(
        XButton Button,
        IReadOnlySet<XButton> HeldWith,
        PressKind PressKind
    );
}