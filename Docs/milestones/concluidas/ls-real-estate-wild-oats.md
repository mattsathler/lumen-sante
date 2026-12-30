# LS Real Estate — 3655 Wild Oats Drive

**Carimbo de entrega:** ENTREGUE — aceite do usuário em 2026-12-30.

Estado em 30/12/2026 — concluída por solicitação do usuário. O aceite inclui o checklist no Legacy. As evidências históricas abaixo não representam testes adicionais no Enhanced.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-30.

Branch `milestone/ls-real-estate-wild-oats` criada de `main` em `3b7dd5e6adc21346218b417e498bbf06c37fd089`, preservando as alterações imobiliárias locais.

## Objetivo e critérios de aceite

Conforme a [decisão](../../decisoes/ls-real-estate-wild-oats.md), publicar a primeira casa de encosta após medição. Dependências incluem LS Real Estate, SHVDNE v3, .NET Framework 4.8 e o interior instalado. Fachada definitiva, garagem e Eclipse Towers ficam fora desta entrega.

- A — Visitar gratuitamente pelo F7 e voltar à origem. As oito ofertas e as finanças permanecem intactas.
- B — Salvar chegada, saída, cama e banho, testar as interações e poder restaurar só esta casa.
- C — Aplicar privacidade, proteger a posição de salvamento e liberar recursos em falha, cancelamento ou troca de médico.

- D — Publicar a nona oferta com a ilustração aprovada, compra por GTA$ 800.000, acesso pelo proprietário e revenda por GTA$ 640.000.

## Plano arquitetural para implementação

Para D, o catálogo v1 associa `wildoats` ao layout medido. Exigir quatro pontos e imagem na publicação. O editor preserva as medições locais da prévia. Usar os fluxos existentes de carteira e portfólio. Limitar a recuperação da sessão ao volume da casa para excluir a rua. A [referência de propriedades do Online](https://github.com/YimMenu/GTA-V-Decompiled-Scripts/blob/master/decompiled_scripts/am_mp_property_int.c) identifica a porta externa.

`EstateCatalog` inclui o layout `stilt` mesmo em instalações antigas sem a oferta. A [referência alt:V](https://docs.altv.mp/gta/articles/references/interiors-and-locations.html) fornece a sonda inicial, a validar no Legacy. O editor seleciona a prévia no F7. `ResidencePreview` associa os pontos a um ID, valida os limites da casa e persiste em JSON por substituição atômica, com retorno aos padrões em caso de corrupção. O endereço de origem pertence apenas à visita do médico. `ResidenceRuntime` mantém uma visita ativa, espera interior e colisão via `StreamedInterior`, usa o mesmo cancelamento, filtro de NPCs, retorno externo e limpeza de Integrity Way. O banho usa o ponto e a orientação medidos. Sem dependências novas.

## Implementação

- [x] D — Incorporar pontos, porta e anúncio à venda.

- [x] A — Adicionar o layout e o acesso gratuito pelo F7.
- [x] B — Separar calibrações locais e integrar cama e banho.
- [x] C — Reutilizar proteção de sessão, privacidade e reversão da transição.

## Validação do Codex

- [x] D — Testar negociação, entrada, retorno, fachada e preservação dos oito anúncios.

- [x] A — Verificar catálogo antigo e preservação das ofertas.
- [x] B — Testar gravação, leitura, dados inválidos e restauração isolada.
- [x] C — Testar retorno por médico e revisar caminhos de cancelamento.
- [x] C — Executar regressões, builds das duas edições e conferir pacote e links.

## Validação no Legacy

- [x] D — Comprar no app, conferir o blip e testar E na entrada e na saída. Conferir posição e orientação após sair.

- [x] A — A pé na rua com médico ativo, usar F7 → Preview Wild Oats. Conferir pisos, vista e privacidade.
- [x] B — Gravar os quatro pontos pelo F7. Sair com E, voltar e conferir chegada e orientação.
- [x] B — Testar o despertador fora do plantão e o banho no box.
- [x] C — Usar Return to street e conferir a origem. Repetir com Esc durante a entrada.
- [x] C — Recarregar na prévia e conferir a recuperação na rua.

## Conclusão

Encerrar após os critérios A–C com evidências de build e aceite no jogo.

Em 30/12/2026, `scripts/Validate-Startup.ps1` aprovou 1.245 verificações. `scripts/Build-Plugin.ps1` concluiu com `-Edition Legacy` e `-Edition Enhanced`. Houve avisos do cache ProjectData e NuGet. As duas DLLs e a cópia de debug têm SHA-256 `0DEFAA7CF1A65EEBB7725958ECABBF176AC2299CDC609312285083509C5DE00A`. O catálogo tem SHA-256 `95C41BEDC1C2242E464642F7955C6A20E61C3E710219474DE697C5EC2DDDBE5E`. Comparados os oito anúncios e imagens com o pacote Integrity30, verificada a extração de `artifacts/LS-Real-Estate-Wild-Oats-Legacy.zip` sem a DLL do ScriptHook. Links locais conferidos no PowerShell. Registro anterior ao aceite final.

## Histórico da tentativa temporária, substituída em 30/12/2026

As duas tentativas no Legacy terminaram após 20 segundos em `lookup` com interior zero e sem mover o personagem. A leitura local do DLC mpApartment confirmou que a casa usa `apa_v_mp_stilts_b` em CH2_05E e depende de conteúdo do grupo de mapas. A busca agora consulta também a origem do interior por tipo. O F7 permite solicitar mapas do Online após 1,5 s de busca sem resultado se o IPL estiver inativo. Essa troca afeta a cidade inteira. **Keep current map** impede a troca quando outro mod gerencia o mapa. Se o plugin solicitou os mapas, solicita a restauração após liberar o interior.

- [x] Simular reinício da cena, ausência de autorização, IPL ativo, saída e cancelamento. 1.237 verificações aprovadas em `scripts/Validate-Startup.ps1`.
- [x] Compilar Legacy e Enhanced com `scripts/Build-Plugin.ps1`. As DLLs dos dois builds, do debug e de `artifacts/LS-Real-Estate-Wild-Oats-Fix-Legacy.zip` têm SHA-256 `F17857AF887B52D2A911CF3AFD670F2DD4905882B358EE2D7879A014E14A9677`.
O ScriptHook interrompeu a chamada após cerca de 5,5 s no Legacy. A etapa temporária foi removida.

## Ativação automática em 30/12/2026

O plugin solicita o carregamento antes da restauração do perfil. Apenas `MapStartupScript` usa `NativeCallResetsTimeout=On`, conforme o [tratamento no SHVDNE](https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced/blob/main/source/core/ScriptDomain.cs#L943-L952). O limite geral permanece inalterado. Não há chamada de restauração do mapa ao sair da casa.

- [x] Testar ativação única, mapa existente, falha e rotina indisponível. `scripts/Validate-Startup.ps1` aprovou 1.207 verificações.
- [x] Executar `scripts/Build-Plugin.ps1` em Legacy e Enhanced. Conferir atributos dos dois scripts e SHA-256 das DLLs de ambas as edições, debug e extração de `artifacts/LumenSante-MP-Startup-Legacy.zip` em `A55DAC9D9F7B74E6C3CF0AA2DBC9612CFCDA850920D896F5FE98CF43A0D04928`.
- [x] No Legacy confirmar a inicialização, a permanência do plugin após carregar os mapas, a entrada pelo F7 e a saída para a rua.

## Oferta publicada em 30/12/2026

A ativação do mapa retornou em 5.339 ms com o IPL ativo no log do Legacy. A prévia carregou, registrou chegada, banho e cama. A saída usa a posição de início da transição bem-sucedida às 13:48:17 UTC, pois `Exit` veio nulo. A porta externa usa um ponto de interação deslocado para a frente da porta do Online em (-174,2531, 503,1949, 137,5228). Altura e orientação externas são estimadas. A recuperação de sessão limita a busca ao interior para excluir a calçada.

`scripts/Validate-Startup.ps1` aprovou 1.267 verificações. `scripts/Build-Plugin.ps1` concluiu em Legacy e Enhanced. SHA-256 de ambas as DLLs e de debug `639B832F2CCBBFE49A997319FAB914F4401A95A426875A7662E05DBB3346124D`. Catálogo `41F48E6FE306C36B6C2C2A35D5618ECCF4B370EA212DBC1EC67650D51B99E27F`. Conferidos os oito cadastros e imagens anteriores, a prévia renderizada em `artifacts/Wild-Oats-Listing.png` e o pacote incremental `artifacts/LS-Real-Estate-Wild-Oats-Sale-Legacy.zip`. O aceite da entrada comercial foi registrado no encerramento.

## Entrega final de 30/12/2026

Implementação conjunta em `624903b`. O usuário pediu o encerramento das três milestones após os ajustes dos marcadores e das logos. As marcações de aceite não indicam observação individual de cada cenário. O ambiente de jogo identificado foi GTA V Legacy. A validação no Enhanced ficou restrita ao build e à inspeção do pacote. As fachadas de Integrity Way e Wild Oats são ilustrações provisórias.

- `scripts/Validate-Startup.ps1` aprovou 1.249 verificações. Builds Legacy e Enhanced concluídos.
- `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Enhanced -OutputDir release` gerou `release/LumenSante.dll` e `release/LumenSante.zip`. O pacote Legacy está em `artifacts/LS-Real-Estate-Final-Legacy.zip`.
- Os dois ZIPs foram extraídos e conferidos. Cada um contém 72 arquivos, incluindo as duas logos e nove fachadas, sem a DLL de referência. SHA-256 da DLL final em ambas as edições e em debug `FA183E00C4B1555A3676274336E1197D868264025CE14BFEA4FBDDB55D3DC137`.
- Links e índices locais verificados sem `scripts/Validate-Docs.ps1`, ausente no repositório.
