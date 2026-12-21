using System;

namespace LumenSante.Interface
{
    internal static class CharacterMenuIcons
    {
        internal static string Subject(string label)
        {
            string name = label.ToLowerInvariant();
            foreach (string prefix in new[] { "intensidade · ", "textura · ", "cor · ", "cor do ", "cor da ", "textura do ", "textura da " })
                if (name.StartsWith(prefix, StringComparison.Ordinal)) { name = name.Substring(prefix.Length); break; }
            if (name == "cabelo" || name == "luzes") return "content_cut";
            if (name == "barba") return "face";
            if (name == "sobrancelhas" || name == "olhos" || name == "cor dos olhos" || name == "óculos") return "visibility";
            if (name == "camisa" || name == "blusa" || name == "jaqueta") return "checkroom";
            if (name == "colete") return "verified_user";
            if (name == "estampa") return "texture";
            if (name == "calçado") return "directions_walk";
            if (name == "braços" || name == "braços / luvas") return "fitness_center";
            if (name == "calça" || name.Contains("peito") || name.Contains("corpo")) return "accessibility";
            if (name == "mochila") return "work";
            if (name == "chapéu") return "school";
            if (name == "brincos") return "hearing";
            if (name == "relógio") return "watch";
            if (name == "pulseira") return "watch_later";
            if (name == "acessório" || name == "marcas extras") return "local_offer";
            if (name == "idade") return "history";
            if (name == "sol") return "wb_sunny";
            if (name == "maquiagem") return "brush";
            if (name == "blush" || name == "batom") return "format_paint";
            if (name == "marcas") return "healing";
            if (name == "pintas") return "grain";
            return "face";
        }

        internal static string Action(string name)
        {
            if (name.StartsWith("Editar") || name.StartsWith("Continuar")) return "edit";
            if (name.StartsWith("Jogar")) return "play_arrow";
            if (name.StartsWith("Salvar")) return "check_circle";
            if (name.StartsWith("Excluir") || name.StartsWith("Confirmar exclusão") || name.StartsWith("Descartar")) return "delete";
            if (name == "Voltar") return "arrow_back";
            if (name == "Fechar") return "exit_to_app";
            if (name.StartsWith("Cancelar")) return "close";
            if (name.StartsWith("Criar")) return "person_add";
            if (name == "Ascendência") return "supervisor_account";
            if (name == "Traços faciais") return "tune";
            if (name == "Cabelo, olhos e pele") return "content_cut";
            if (name == "Roupas") return "checkroom";
            if (name == "Acessórios") return "watch";
            return "person";
        }

        internal static void SliderLabels(CharacterMenuEntry row)
        {
            if (!row.Slider) return;
            if (row.Label == "Semelhança" || row.Label == "Tom de pele") { row.MinimumLabel = "Pai"; row.MaximumLabel = "Mãe"; }
            else if (row.Label == "Largura do nariz" || row.Label == "Largura do maxilar")
            { row.MinimumLabel = "Estreito"; row.MaximumLabel = "Largo"; }
            else if (row.Label == "Abertura dos olhos") { row.MinimumLabel = "Aberto"; row.MaximumLabel = "Fechado"; }
            else if (row.Label == "Pescoço") { row.MinimumLabel = "Fino"; row.MaximumLabel = "Grosso"; }
        }
    }
}
