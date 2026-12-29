using System;
using System.Globalization;

namespace Infection.Core
{
    /// <summary>The numbers are sent between players, so never reuse or reorder them.</summary>
    public enum MessageType
    {
        Hello = 1,
        AskDisguise = 2,
        AskUndisguise = 3,
        AskVoice = 4,
        YouAreMimic = 5,
        DisguiseStarted = 6,
        DisguiseEnded = 7,
        VoicePlayed = 8,
        Refused = 9,
        RoundSkipped = 10,
        RoundEnded = 11,
    }

    /// <summary>One message between players. A and B depend on the type.</summary>
    public sealed record WireMessage(MessageType Type, uint Round, ulong A, ulong B)
    {
        private const string Prefix = "\u0001INFECT1";
        private const int MaxLength = 256;

        public string Encode()
            => string.Join("|", Prefix, ((int)Type).ToString(CultureInfo.InvariantCulture),
                Round.ToString(CultureInfo.InvariantCulture),
                A.ToString(CultureInfo.InvariantCulture), B.ToString(CultureInfo.InvariantCulture));

        public static bool TryDecode(string? text, out WireMessage? message)
        {
            message = null;
            if (text == null || text.Length > MaxLength) return false;
            var p = text.Split('|');
            if (p.Length != 5 || p[0] != Prefix) return false;
            if (!int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out int type)
                || !Enum.IsDefined(typeof(MessageType), type)
                || !uint.TryParse(p[2], NumberStyles.None, CultureInfo.InvariantCulture, out uint round)
                || !ulong.TryParse(p[3], NumberStyles.None, CultureInfo.InvariantCulture, out ulong a)
                || !ulong.TryParse(p[4], NumberStyles.None, CultureInfo.InvariantCulture, out ulong b)) return false;
            message = new WireMessage((MessageType)type, round, a, b);
            return true;
        }

        /// <summary>Stops a client from posing as the host.</summary>
        public bool IsAllowedFrom(bool senderIsHost)
            => senderIsHost || Type == MessageType.Hello || Type == MessageType.AskDisguise
               || Type == MessageType.AskUndisguise || Type == MessageType.AskVoice;
    }
}
