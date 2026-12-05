namespace SER494.Gameplay.ExplorationMenu.Unity
{
    public static class ExplorationMenuInputGate
    {
        public static bool IsOpen { get; internal set; }

        public static void SetModalOpen(bool isOpen)
        {
            IsOpen = isOpen;
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(
            UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            IsOpen = false;
        }
    }
}
