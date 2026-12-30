using System;
using System.IO;

namespace LumenSante.Runtime
{
    internal sealed class ShowerCalibration
    {
        int held=-1, last;
        bool repeating;
        internal bool Active { get; private set; }
        internal int Right { get; private set; }
        internal int Forward { get; private set; }
        internal int Up { get; private set; }

        // Keep integer centimetres so opposite steps cancel exactly.
        internal bool Press(int key,int now)
        {
            if (key<0) { held=-1; return false; }
            if (held==key)
            {
                if (key==0 || key==5 || unchecked(now-last)<(repeating ? 65 : 350)) return false;
                repeating=true;
            }
            else repeating=false;
            held=key;
            last=now;
            switch (key)
            {
                case 0: Right=Forward=Up=0; break;
                case 4: Right=Math.Max(-100,Right-1); break;
                case 6: Right=Math.Min(100,Right+1); break;
                case 8: Forward=Math.Min(100,Forward+1); break;
                case 2: Forward=Math.Max(-100,Forward-1); break;
                case 7: Up=Math.Max(-100,Up-1); break;
                case 9: Up=Math.Min(100,Up+1); break;
                case 5: break;
                default: return false;
            }
            Active=true;
            return true;
        }

        internal static void Save(string root,string record)
        {
            var folder=Directory.CreateDirectory(Path.Combine(root,"real-estate","exports"));
            File.AppendAllText(Path.Combine(folder.FullName,"shower-positions.txt"),record+Environment.NewLine);
        }
    }
}
