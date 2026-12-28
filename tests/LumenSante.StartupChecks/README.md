# StartupChecks

Verificações gerenciadas sem GTA, organizadas pelo domínio coberto. O projeto permanece em `tests/LumenSante.StartupChecks` e referencia `src/LumenSante/LumenSante.csproj`.

- `Academics/`: calendário, matrícula e regras da ULSA.
- `Apps/`: registro de apps, agenda e notificações do telefone.
- `Characters/`: perfis e streaming da cena de mugshot.
- `Hud/`: preparo seguro das texturas compartilhadas com o celular.
- `Persistence/`: stores e relógio de sessão.
- `Runtime/`: veículo, carteira, taxa do relógio e estado de saúde.
- `Startup/`: fluxo de abertura e regressões de auditoria.
- `Support/`: fakes e auxiliares compartilhados.
- `Program.cs`: ponto de entrada que executa os grupos.

Execute todos os grupos com `scripts/Validate-Startup.ps1`.
