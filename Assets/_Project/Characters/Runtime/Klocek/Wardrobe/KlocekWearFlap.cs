namespace HideAndSeek.Characters
{
    /// <summary>
    /// Cloth of a wearable hanging from the hips (the shapes on <see cref="WearJoint.Flap"/>): where it hangs at rest,
    /// so <see cref="KlocekWearFlapSim"/> can let the legs push it and let it swing and settle. All numbers in root
    /// space at rest like the shapes themselves.
    /// </summary>
    public struct WearFlap
    {
        /// <summary>True: a skirt all round the legs; false: a panel in front of them (an apron).</summary>
        public bool Ring;
        /// <summary>Height of the line it hangs from and of its hem.</summary>
        public float Top, Bottom;
        /// <summary>
        /// Inner face of the cloth at the top / at the hem. Ring: radii across (X) and along (Z) of its outline round
        /// (0, <see cref="CenterZ"/>), exponent <see cref="N"/>. Panel: X = half width, Z = distance in front of the body.
        /// </summary>
        public float TopX, TopZ, BottomX, BottomZ, N, CenterZ;
        /// <summary>Height of the idle ripple at the hem (0 = still cloth) and how far movement makes it trail (metres at the hem per m/s).</summary>
        public float Wave, Sway;
    }
}
