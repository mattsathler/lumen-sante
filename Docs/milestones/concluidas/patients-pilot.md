# patients-pilot

**Branch:** `milestone/patients-pilot`, base main `8644f6cf2a7207894600d4007465f9e3f1c639e7`.

**Status:** entregue em 27/12/2026. O refino anterior foi substituído em 27/12/2026 por solicitação do usuário.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-27.

**Carimbo de entrega:** ENTREGUE — aceite do usuário em 2026-12-27.

## Entrega

Após o commit de implementação `23f202b`, o comando `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Legacy` gerou o pacote final com zero erros e avisos. A DLL foi copiada para `release/LumenSante.dll` e o conteúdo de `artifacts/Legacy` foi compactado com `ZipFile.CreateFromDirectory` em `release/LumenSante.zip`. As 59 entradas foram conferidas por SHA-256. O pacote inclui LemonUI e exclui a DLL de referência do ScriptHookVDotNet.

- DLL — `4A18071E32BB08105B427EE97989B3EEDBADCA2E652288FEA8F934E02D0496A0`
- ZIP — `4FFBDF23326484179F5A3535BBAB32D7D08B01635CE686B6328BA43CFF5A4377`

A versão de produto da entrega incorpora o commit de implementação. O hash de debug registrado adiante corresponde à compilação anterior ao commit.

## Objetivo e escopo confirmado

Simular uma visita procedural e persistente ao Eclipse, do ingresso pela rua à saída física. O paciente passa pela recepção, conversa com a recepcionista, espera sentado na Clínica e vai sozinho ao consultório de um médico NPC de plantão. Ao fim do atendimento retorna à porta principal. O jogador pode observar todo o ciclo sem interagir.

A [decisão revisada](../../decisoes/recepcao-e-leitos.md) substitui a chamada manual, a condução a leito e o encerramento por menu. Ficam fora do piloto diagnósticos, internação, exames do jogador, remuneração do jogador e continuidade entre processos do GTA.

## Dependências

- [Hospital Anchors](hospital-anchors.md) e interior Eclipse com a malha e o mobiliário do catálogo.
- [LSHP](lshp.md) para teto global e uniformes, [medical-duty](medical-duty.md) para equipe e escala.
- As tarefas de [clinical-working](clinical-working.md), [blood-driver](blood-driver.md) e [xray-mri](../em-andamento/xray-mri.md) permanecem separadas do ciclo ambiental.

## Critérios de aceite

1. A admissão exige vaga na recepção e respeita o teto global até a travessia da porta. ID, modelo e nome completo em inglês são estáveis e nomes ativos são únicos.
2. Só há conversa diante de um posto atendido. Sem cadeira livre na Clínica, a visita aguarda na origem. A fila da Clínica respeita ordem de chegada.
3. A espera sentada tem duração variável. Cada médico NPC disponível chama uma visita por vez para a cadeira de paciente da sua sala. Salas distintas podem atender simultaneamente. A troca de turno e as falhas de rota preservam a visita.
4. O atendimento exige paciente e médico presentes. Sua duração é sorteada uma vez por visita. A saída é automática e o registro só é removido após cruzar a porta. Nenhuma fase depende da posição, plantão ou comando do jogador.
5. Reload e afastamento preservam identidade, fases, reservas e tempo restante. Arquivos inválidos ou futuros não provocam duplicação ou perda silenciosa.

## Plano arquitetural para implementação

- O catálogo embutido Eclipse.tsv usa 16 vagas de paciente na recepção, três balcões Counter com FrontDesk, oito cadeiras Clinic e quatro pares Office/Doctor. Pares de entidades do interior — 1409/82, 1410/94, 1411/88 e 1412/605.
- VisitBook valida as transições, identidade e exclusividade. O arquivo JSON v2 da sessão usa cópia anterior e substituição atômica. Converter a condução antiga em retorno à espera. Visitas já atendidas em leito saem automaticamente. Preservar o restante das visitas v1.
- HospitalPopulation materializa os atores. HospitalVisits dirige a navegação, aguarda o cenário sentado e conta o tempo ativo. Reservar a cadeira da Clínica para retorno durante a ida à sala. Na falta de médico durante a consulta, pausar o relógio até a substituição. A saída usa a porta principal. Salvar nas mudanças, periodicamente e no descarregamento.
- ClinicalRuntime deixa de oferecer chamada e saída manuais. O fluxo de consultório não usa as APIs de atendimento em leito. Testar o domínio com StartupChecks e verificar as referências de cenário no catálogo. Build Release com a API existente.

## Checklist de implementação

- [x] Manter entrada, reservas de recepção, conversa e fila de oito cadeiras da Clínica.
- [x] Vincular cada consultório a um médico de plantão e reservar a cadeira correta.
- [x] Encaminhar o paciente por navmesh sem escolta e recuperar falha de rota ou perda do médico.
- [x] Variar os intervalos de chegada, espera e consulta.
- [x] Executar a cena de atendimento sentado e iniciar a saída automaticamente.
- [x] Preservar a vaga LSHP até a passagem física pela porta.
- [x] Persistir identidade, fase, reservas e tempo restante, com migração da versão anterior.
- [x] Remover as ações manuais do piloto e isolar as tarefas clínicas do jogador.

## Validação pelo agente, sem GTA

- [x] Testar catálogo, pareamento, capacidade, reservas, filas e recuperação.
- [x] Testar consultas simultâneas, relógios, interrupções e saída condicional.
- [x] Testar reload, migração, duplicatas e arquivos inválidos ou futuros.
- [x] Inspecionar o fluxo para excluir dependências de comando e escolta pelo jogador.
- [x] Executar builds Release e regressões. Conferir links e artefatos.

## Validação ingame, dependente do GTA do usuário

- [x] Sem iniciar plantão, observar entrada pela rua, atendimento no balcão e caminhada até a Clínica.
- [x] Verificar alinhamento nas duas fileiras de quatro cadeiras perto de (-688, 342, 82).
- [x] Aguardar sem interagir e conferir a ida ao consultório, a conversa sentada e o atendimento simultâneo em salas distintas.
- [x] Confirmar que ninguém pede escolta, interação ou encerramento ao jogador.
- [x] Observar a saída pela porta, liberação da vaga e próxima admissão.
- [x] Conferir fila cheia, caminho bloqueado e falta ou troca de funcionário.
- [x] Recarregar na espera, na consulta e na saída. Verificar identidade, continuidade e ausência de duplicatas.
- [x] Afastar-se, voltar e trocar de perfil. Conferir o limite LSHP e registrar edição, build do GTA e versão do mapa.

## Critério de conclusão

O usuário confirmou o aceite pelo pedido de encerramento em 27/12/2026. As marcações ingame registram esse aceite geral. O log da sessão Legacy 1.0.3889.0 com API 3.9.0.0 e ASI 3.9.0.6 registrou consultas simultâneas, saída e novas chamadas. A DLL instalada coincide com o build aceito. A versão exata do mapa instalado não foi informada. O catálogo usa o Eclipse 1.6. Não há confirmação separada no Enhanced.

## Evidências da revisão autônoma em 27/12/2026

- `scripts/Validate-Startup.ps1` passou em 820 verificações. VisitChecks testa reservas, ordem das filas, perda de funcionário, retorno por falha, quatro pares de cadeiras, consultas simultâneas, tempo ativo, saída, migração de escolta e atendimento em leito, dados inválidos e versão futura.
- Em uma cópia temporária dos registros v1 do Legacy, o construtor de produção de VisitBook preservou os 24 IDs, nomes e modelos na mesma ordem. Dezesseis visitas continuaram na fila e sete sentadas. A que seguia o jogador retomou o caminho até a cadeira original. Nenhum arquivo instalado foi alterado.
- `tools/Eclipse/anchors.py` regenerou o mesmo catálogo e verificou que os 43 acessos de recepção, balcão, Clínica, consultórios e médicos pertencem ao mesmo componente navegável. Altura de assento adotada na Clínica de 0,48 m acima do pivô. Confirmar as poses no jogo.
- Inspeção de HospitalVisits, ClinicalRuntime e DutyRuntime confirmou a retirada dos comandos de chamada e saída e da escolta do piloto. A visita ambiental fica fora da seleção de pacientes em leitos para coleta e imagem. O ciclo autônomo não fornece alvos para essas tarefas.
- O simulador usa intervalos iniciais de 5 a 12 segundos entre tentativas de admissão, 12 a 25 segundos de espera mínima sentada e 30 a 60 segundos de consulta efetiva. A disponibilidade pode aumentar a espera. A conversa com a recepcionista dura 6,5 segundos.
- A sessão grava `visits-<início do processo>.json` a cada transição, a cada cinco segundos durante a espera ou consulta e no descarregamento. O relógio pausa fora da área carregada. A posição ao retomar pode ser o acesso do anchor salvo. O limite LSHP conta visitas em todas as fases até cruzar a porta.
- Builds Release com `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1` para Enhanced. DLL em `debug/LumenSante.dll`, SHA-256 `482538B52DA08902AB10E462E7E9D05EA185DB2E03D4EE79566DB3BF7F8ABA4F`. O script Validate-Docs.ps1 não existe no repositório. A verificação direta cobriu os 12 links locais de entrada e saída da página, o plano, o carimbo e a separação dos testes ingame.

## Diagnóstico no jogo

Em `scripts/LumenSante/startup.log`, acompanhar o mesmo ID nos eventos `Talking`, `Queue`, `Seated`, `ToOffice`, `Visit called`, `Consulting`, `Leaving` e `Visit exited`. A nova versão registra a sala atribuída e o médico responsável. Os registros periódicos mostram ocupação e limite.

Na primeira versão Legacy, 16 visitas ficaram presas na recepção. O ajuste anterior à revisão espera a saída da cadeira, recupera o ped pelo acesso livre e alterna as tentativas de balcão. Os registros `Visit retry`, `Visit seat recovery` e `Visit route blocked` permitem localizar interrupções. Os dados de uma sessão posterior mostraram avanço à Clínica. A validação visual do ciclo completo permanece pendente.
