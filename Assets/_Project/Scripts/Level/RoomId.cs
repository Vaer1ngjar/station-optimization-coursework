namespace MyTestDip.Level
{
    // Комнаты уровня из docs/LEVEL.md. По ним сбор метрик поймёт, каким маршрутом идёт игрок.
    public enum RoomId
    {
        Hall,
        Corridor,
        GuardRoom,
        Storage,
        Archive,
        Vault,
        Office,
        TechCorridor,
        Loading,

        // Сектор 1 (концепция v2). Новые значения только в конец, чтобы не сбить старую сцену Level01.
        S1_Hall,
        S1_Corridor,
        S1_Storage,
        S1_BreakRoom,
        S1_GuardPost,
        S1_TechRoom,
        S1_GateRoom,

        // Сектор 1, схема версии 4 (кольцо вокруг атриума). Только в конец.
        S1_Atrium,
        S1_Lab,
        S1_Server,
        S1_Living,
        S1_Power,
        S1_Balcony,

        // Сектор «Медблок и реактор» (LEVEL.md версия 5). Только в конец.
        Med_Sluice,
        Med_Pocket,
        Med_Reception,
        Med_Wards,
        Med_Doctor,
        Med_LowerCorridor,
        Med_Storage,
        Med_CentralCorridor,
        Med_Generator,
        Med_WestCorridor,
        Med_Server,
        Med_UpperCorridor,
        Med_EastCorridor,
        Med_BioLab,
        Med_Transit,
        Med_Vault
    }
}
