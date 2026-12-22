using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace LumenSante.Persistence
{
    internal sealed class DutyStore<T> where T : class
    {
        readonly string path;
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        readonly Func<T,bool> valid;
        bool recovered;
        internal T Data { get; private set; }
        internal DutyStore(string path, Func<T> create, Func<T,bool> valid, int maxVersion = 1)
        {
            this.path = path;
            this.valid = valid;
            foreach (var file in new[] { path, path + ".bak" })
            {
                if (!File.Exists(file)) continue;
                try
                {
                    var text = File.ReadAllText(file);
                    var header = json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(text);
                    if (header.TryGetValue("Version", out var v) && Convert.ToInt32(v) > maxVersion)
                        throw new NotSupportedException("Versão futura de plantões");
                    var loaded = json.Deserialize<T>(text);
                    if (!valid(loaded)) throw new InvalidDataException();
                    Data = loaded;
                    recovered = file != path;
                    return;
                }
                catch (NotSupportedException) { throw; }
                catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException ||
                    ex is InvalidDataException || ex is FormatException || ex is NullReferenceException || ex is OverflowException)
                { recovered = true; }
            }
            if (recovered) throw new InvalidDataException("Escala inválida e sem backup utilizável");
            Save(create());
        }

        internal void Save(T next)
        {
            if (!valid(next)) throw new InvalidDataException("Escala inválida");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + "." + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(temp, json.Serialize(next));
                if (File.Exists(path)) File.Replace(temp, path, recovered ? temp + ".invalid" : path + ".bak");
                else File.Move(temp, path);
                recovered = false;
                Data = next;
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
