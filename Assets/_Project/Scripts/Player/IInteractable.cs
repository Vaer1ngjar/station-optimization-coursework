namespace MyTestDip.Player
{
    // Всё, с чем игрок может взаимодействовать по кнопке E: предметы, позже двери и рычаги.
    // В метод передаётся тот, кто взаимодействует, — например, чтобы бутылка попала ему в руку.
    public interface IInteractable
    {
        void Interact(PlayerInteractor interactor);
    }
}
