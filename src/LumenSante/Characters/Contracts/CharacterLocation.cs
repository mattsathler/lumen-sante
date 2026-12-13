using System;

namespace LumenSante
{
    // Persisted values only: no GTA handles or engine objects.
    public sealed class CharacterLocation
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float Heading { get; set; }
        public bool IsValid => Finite(X) && Finite(Y) && Finite(Z) && Finite(Heading) &&
            Math.Abs(X) < 10000 && Math.Abs(Y) < 10000 && Z > -500 && Z < 3000;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        internal CharacterLocation Copy() => new CharacterLocation { X = X, Y = Y, Z = Z, Heading = Heading };
    }
}
