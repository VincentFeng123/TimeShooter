namespace TimeShooter
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool Interact(PlayerInventory inventory);
    }
}
