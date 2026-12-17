namespace HardwareHub.ViewModels
{
    // One connector on the sign-in board per form field: Key is the model property, Label the silkscreen text
    public record AuthBoardNode(string Key, string Label);

    public record AuthBoardModel(string Kind, IReadOnlyList<AuthBoardNode> Nodes, bool Fault);
}
