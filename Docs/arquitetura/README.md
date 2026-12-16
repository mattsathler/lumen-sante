# Arquitetura

- [Entrada, contrato de personagens e persistência de retorno](plugin-start.md)
- [Character Selection: investigação e diagnóstico](character-selection-viabilidade.md)

Registre aqui as decisões técnicas e as validações de plataforma. O protótipo atual usa ScriptHookVDotNet Enhanced, C# e uma DLL compilada, sem RAGE Plugin Hook. A execução no GTA V Enhanced e a compatibilidade do hospital customizado ainda precisam de validação.

A direção V2 sugere um núcleo modular para carreira, especializações, callouts, agenda, diagnóstico, exames e passivas. Essa divisão é uma recomendação de planejamento, não uma arquitetura fechada. A câmera, o avanço de tempo, as interfaces próprias e a voz exigem provas de viabilidade antes da escolha de implementação. Consulte [pendências](../roadmap/pontos-em-aberto.md).

- [Criador próprio: implementação e validação](criador-proprio.md)
- [Identidade no pause e dinheiro pessoal](identidade-pause-e-dinheiro.md)
- [Integração de veículo, celular e serviços](veiculo-e-celular-do-jogador.md)
- [Celular próprio: viabilidade de HTML/CSS e renderização](celular-proprio-viabilidade.md)
- [Celular próprio: operação, dados e diagnóstico](celular-proprio-operacao.md)
