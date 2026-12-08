using System.Collections.Generic;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The player models a <see cref="BlockyCharacter"/> can show (console command switchmodel): 0 = the blocky
    /// character (default), 1..3 = the low poly human looks (<see cref="LowPolyHumanSkin"/>), 4 = Klocek 2.0
    /// (<see cref="KlocekSkin"/>). All of them hang on the same blocky rig.
    /// </summary>
    public static class CharacterModels
    {
        public const int Blocky = 0;
        public const int Klocek = LowPolyHumanData.VariantCount + 1;
        public const int Count = Klocek + 1;

        /// <summary>Polish names of the models (index = model id).</summary>
        public static readonly string[] Names = { "Klocki", "Dres", "Robotnik", "Kurtka", "Klocek" };

        /// <summary>False when the model's data is missing (the low poly human resources).</summary>
        public static bool Available(int id) => id == Blocky || id == Klocek || (id > 0 && id < Klocek && LowPolyHumanData.Available);

        /// <summary>Shows model <paramref name="id"/> on <paramref name="c"/>.</summary>
        public static void Apply(BlockyCharacter c, int id)
        {
            if (c == null) return;
            if (!Available(id)) id = Blocky;
            // Turn the old look off first: each of them un-hides the blocky boxes when it goes.
            if (id != Klocek) KlocekSkin.Apply(c, false);
            LowPolyHumanSkin.Apply(c, id > 0 && id < Klocek ? id : 0);
            if (id == Klocek) KlocekSkin.Apply(c, true);
        }

        /// <summary>Model currently shown on <paramref name="c"/>.</summary>
        public static int Of(BlockyCharacter c)
        {
            if (KlocekSkin.IsOn(c)) return Klocek;
            return LowPolyHumanSkin.VariantOf(c);
        }

        // Players wearing Klocek 2.0, by nick: other bodies built for the same player (emote / pose previews, the dead
        // lobby avatar, cinematic puppets) come out of BlockyCharacterFactory in the same look.
        static readonly HashSet<string> KlocekNicks = new HashSet<string>();

        /// <summary>Remembers (or forgets, for any other model) that the player <paramref name="nick"/> wears Klocek 2.0.</summary>
        public static void Remember(string nick, int id)
        {
            if (string.IsNullOrEmpty(nick)) return;
            if (id == Klocek) KlocekNicks.Add(nick);
            else KlocekNicks.Remove(nick);
        }

        /// <summary>Model to give a new body built for the player <paramref name="nick"/>.</summary>
        public static int ForNick(string nick) => !string.IsNullOrEmpty(nick) && KlocekNicks.Contains(nick) ? Klocek : Blocky;
    }
}
