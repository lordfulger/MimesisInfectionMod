namespace Infection.Core
{
    /// <summary>Rules the host controls. Times are in seconds.</summary>
    public sealed class InfectionSettings
    {
        public bool Enabled { get; set; } = true;
        public int MinPlayers { get; set; } = 3;
        public double PickDelay { get; set; } = 30;
        public double DisguiseDuration { get; set; } = 45;
        public double DisguiseCooldown { get; set; } = 30;
        public double VoiceCooldown { get; set; } = 4;
        public bool SurvivorsCanHurtEachOther { get; set; } = true;
    }
}
