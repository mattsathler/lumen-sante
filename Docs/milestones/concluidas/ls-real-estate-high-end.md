# LS Real Estate — apartamento de alto padrão

**Carimbo de entrega:** ENTREGUE — aceite do usuário em 2026-12-30.

Estado em 30/12/2026 — concluída por solicitação do usuário. O aceite inclui o checklist no Legacy. As evidências históricas abaixo não representam testes adicionais no Enhanced.

**Carimbo de prontidão:** PRONTA-PARA-DESENVOLVER — refino concluído em 2026-12-30.

Branch `milestone/ls-real-estate-high-end` criada de `main` em `3b7dd5e6adc21346218b417e498bbf06c37fd089`. A implementação foi integrada com a milestone base.

Escopo aprovado pelo usuário em 29/12/2026 conforme a [decisão do piloto](../../decisoes/ls-real-estate-high-end.md).

## Ampliação aprovada em 30/12/2026

Publicar a oitava oferta em Pillbox Hill por GTA$ 350.000 com ilustração provisória. Preservar os sete cadastros, a visita gratuita e os pontos gravados de saída, cama e banho. Descartar a chegada incorreta mesmo com a calibração local instalada.

## Objetivo e escopo

Permitir que o médico visite um apartamento de alto padrão no modo história, durma, tome banho e saia pela porta certa. O F7 deve oferecer o layout `high` para novas exportações. Manter os sete imóveis publicados e seus identificadores, preços, fotos e interiores atuais.

**Piloto aprovado** — 4 Integrity Way, apartamento 30. A [referência de interiores do bob74_ipl](https://github.com/Bob74/bob74_ipl/wiki/GTA-Online:-High-end-apartments) indica `(-35.31277, -580.4199, 88.71221)` como ponto de pesquisa. A coordenada serve para localizar o interior. A chegada do jogador, a porta de rua e os móveis exigem medições próprias. A referência é de FiveM e não comprova disponibilidade em modo história.

Começar por uma unidade para validar piso, iluminação, vista das janelas e compatibilidade com Legacy e Enhanced. Antes de publicar uma oferta, confirmar com o usuário o endereço, a fachada e o preço. O primeiro ensaio usa acesso de desenvolvimento pelo F7, sem compra ou alteração da carteira.

## Dependências e limites

- Seguir a [decisão imobiliária](../../decisoes/ls-real-estate.md), a [milestone base](../em-andamento/ls-real-estate.md) e a [calibração do banho](../../arquitetura/banho-residencial.md). Usar os recursos do jogo instalado via SHVDNE v3. O projeto antigo é apenas referência histórica.
- O F7 já enumera `EstateCatalog.Layouts`. O carregamento usa `NativeInteriorStreaming` e `StreamedInterior`. A entrada, a área de visita e a recuperação de sessão dependem de `InteriorLayout`. O banho reconhece `low`, `mid`, `high` e `stilt`.
- Fora do escopo ficam garagem, personalização, outros apartamentos de luxo, mudanças de preço dos imóveis atuais e distribuição de arquivos do GTA.

## Histórico do piloto em 29/12/2026

- **Decisões vigentes** — preservar as sete ofertas, a posse por médico, o catálogo portável e o retorno externo antes de substituir o modelo do personagem. A prévia não pode gerar débito, título de propriedade ou blip permanente.
- **Decisão aprovada** — implementar o piloto gratuito pelo F7. Oferta comercial, foto, preço e endereço externo definitivo pertencem a outra entrega após validação.
- **Detalhes técnicos** — o [índice de interiores do alt:V](https://docs.altv.mp/gta/articles/references/interiors-and-locations.html) também lista o ponto de pesquisa do apartamento 30. As duas referências comunitárias não determinam os pontos de uso, o piso ou a necessidade de IPL no modo história. Esses dados precisam de verificação no jogo.
- **Fora do escopo** — a [questão de garagens e compartilhamento](../../roadmap/pontos-em-aberto.md) permanece independente da visita ao interior.

## Plano arquitetural para implementação

1. **Catálogo e exportação (A)** — `EstateCatalog.Load` valida o terceiro `InteriorLayout`. Manter o formato versão 1 e os campos anteriores. Distinguir ponto de busca, chegada, saída e cama. Garantir compatibilidade com pacotes sem `high`. `ResidenceEditor` já enumera `catalog.Layouts` e grava `InteriorId`. O comando de prévia deve conservar a ficha em edição, inclusive a foto.
2. **Visita temporária (A, B)** — `ResidenceRuntime` recebe a seleção do F7 e captura médico, posição e orientação de origem em pé na rua. Manter o estado temporário separado de `EstateService.Enter`, que exige posse. Impedir visitas aninhadas. Expor saída de emergência por F7 além de **E** junto à porta. Encerrar a prévia sem consumir saldo e sem criar oferta artificial.
3. **Carregamento (B, D)** — reutilizar `ResidenceActivity`, `NativeInteriorStreaming` e `StreamedInterior` com cena remota. Resolver o interior por coordenadas em cada visita. Aguardar prontidão, posicionamento e colisão por ticks, com o limite de viagem de 20 segundos. Registrar estágio e coordenadas em `startup.log`. Se houver falha, restaurar o jogador ao ponto de origem, liberar foco, câmera e controles, desfazer apenas os recursos adquiridos e manter a cena de terceiros intacta.
4. **Interações (C)** — parametrizar limites de altura e proximidade para saída, cama e box, com dados específicos do layout. Reutilizar `ResidenceActivity.Wake`, o bloqueio de sono em plantão, a busca da porta em `ShowerDoor` e a calibração numérica em `ResidenceShower`. Substituir a escolha binária de `ShowerSequence` por tratamento explícito de `high`. Registrar medições com F7 na prévia e impedir o uso de pontos de outro layout quando faltarem dados.
5. **Sessão e limpeza (D)** — na prévia, resolver o retorno pela posição externa capturada, inclusive no salvamento periódico e ao abrir o editor. O resolvedor de `PluginStart` precisa considerar a prévia antes de recorrer a `EstateService.Exterior`, que atualmente consulta apenas a visita comercial e as ofertas. Descartar o contexto ao sair, abortar ou trocar de médico. Não gravar handles nativos nem substituir o último ponto seguro por coordenadas da prévia.
6. **Oferta (E)** — publicar `integrity30` em `EstateCatalog` com os quatro pontos obrigatórios e a fachada. Reservar a calibração local para o F7. Validar o interior em `ResidenceRuntime` na compra e na prévia. Cobrir os dois andares em `InteriorLayout.Contains` para recuperação de sessão.
7. **Verificações** — estender `EstateChecks`, `FlowChecks` e os testes simulados de streaming. Executar os scripts de regressão e de build das duas edições, comparar os sete registros e hashes das fachadas, conferir a ausência de dependências do jogo no pacote e atualizar a DLL de debug.

A prévia permite gravar pontos de chegada, saída, cama e banho em arquivo de desenvolvimento por instalação. A posição inicial de teste e as referências geométricas são candidatas até a inspeção no GTA.

## Critérios de aceite

| ID | Comportamento observável |
| --- | --- |
| A | O F7 permite testar e exportar `high`. A ficha abre em outra instalação com o mesmo layout. Catálogos antigos continuam válidos. |
| B | A visita começa em piso seguro, com interior visível e controles funcionais. Sair devolve o personagem à porta da visita. |
| C | A cama oferece o seletor de horário fora do plantão. O box oferece banho com câmera, água e posição próprias. Nenhuma ação aparece em outro andar. |
| D | Falha, cancelamento ou interrupção liberam os recursos da visita. O editor e a recarga retornam à porta externa, sem carregar o modelo dentro do apartamento. |
| E | O catálogo oferece oito imóveis e a prévia não gera título, blip ou débito. |

## Implementação

- [x] A — Cadastrar o ID lógico `high` e validar os pontos obrigatórios sem alterar a leitura de catálogos anteriores.
- [x] A — Adicionar prévia de desenvolvimento no F7 com retorno ao ponto de partida.
- [x] A — Permitir exportar a ficha com foto e `InteriorId` sem publicar a oferta.
- [x] B — Verificar a busca do interior no Legacy. Manter a validação específica do Enhanced separada.
- [x] B — Medir separadamente o ponto de busca, a chegada com orientação e o acesso à saída.
- [x] B — Validar carregamento e colisão antes de liberar o jogador.
- [x] C — Definir limites horizontais e verticais por andar para cama, box e saída.
- [x] C — Configurar detecção da cama, gravação do ponto pelo F7 e integrar o despertador existente.
- [x] C — Integrar o centro do box e a orientação gravados ao cálculo da câmera e do jato. Evitar que valores de `low` sejam usados por padrão.
- [x] D — Restaurar foco, câmera, roupa, controles e estado anterior do interior em falhas e interrupções.
- [x] D — Reconhecer a visita na sessão sem confundir ruas, apartamentos vizinhos ou outros andares com o interior.
- [x] E — Isolar o piloto do catálogo comercial, da carteira e dos blips.

A confirmação de IPL, mobília e medidas depende do GTA. A busca atual usa o interior nativo sem forçar IPL adicional. A chegada interna é independente da sonda. Chegada e saída podem ser gravadas separadamente. A cama usa a busca pelo modelo `v_16_bdr_mesh_bed` e o box procura portas do jogo. Uma posição gravada no F7 tem prioridade sobre a busca automática. O arquivo local fica em `scripts/LumenSante/real-estate/high-apartment.json`. Ver [guia do piloto](../../../README.md#prévia-de-alto-padrão).

## Validação do Codex

- [x] A — Testar leitura do catálogo anterior e ida e volta da ficha `high` com fachada.
- [x] B — Simular busca tardia e colisão indisponível com limite de tempo.
- [x] B — Testar duas portas distintas associadas ao mesmo layout.
- [x] C — Testar exclusão de pontos no piso errado e independência dos ajustes de banho.
- [x] D — Simular cancelamento, descarte do editor e recuperação de sessão em endereço externo.
- [x] D — Confirmar que a limpeza preserva recursos já ativos de terceiros.
- [x] E — Testar oferta oculta, saldo insuficiente, compra em um perfil, persistência e revenda por 80% do valor pago.
- [x] E — Comparar os sete registros atuais e as fotos antes e depois da integração.
- [x] Executar `scripts/Validate-Startup.ps1` e os builds Legacy e Enhanced. Conferir catálogo, imagens e hashes dos pacotes.

## Validação no jogo pelo usuário

Primeira rodada no Legacy. Registrar separadamente o resultado do Enhanced quando disponível.

- [x] A — Na rua a pé, abrir **F7 → Preview high apartment**. Conferir o retorno com **F7 → Return to street**.
- [x] B — Percorrer os cômodos e conferir pisos, escadas, mobília, iluminação e vista externa.
- [x] B — Conferir a chegada e a saída junto à porta interna. Sair com E e repetir a prévia pelo F7.
- [x] C — Ao lado da cama, usar **Record bedside** se necessário. Fora do plantão, programar o despertar e conferir o relógio ao acordar.
- [x] C — No box, usar **Record shower and facing** se necessário. Testar o banho em ambos os modelos e confirmar enquadramento, jato e restauração da roupa.
- [x] C — Passar pelo piso acima ou abaixo dos móveis e conferir a ausência de avisos indevidos.
- [x] D — Cancelar durante o carregamento e conferir retorno, câmera e controles.
- [x] D — Abrir o editor dentro da unidade e confirmar o retorno à rua.
- [x] D — Recarregar o plugin durante a visita e confirmar a porta externa.
- [x] E — Comparar o saldo, o extrato e o portfólio antes e depois da prévia.

- [x] E — Conferir a ilustração, comprar por GTA$ 350.000, visitar pela rua, salvar no andar de baixo e conferir o retorno. Revender por GTA$ 280.000.

## Publicação em 30/12/2026

- [x] Publicar `integrity30` com a ilustração original provisória. Integrar a saída, a cama e o banho de `high-apartment.json`. Ignorar a chegada rejeitada ao carregar a prévia, sem editar o arquivo do jogador.
- [x] Usar a porta externa de [freemode](https://github.com/YimMenu/GTA-V-Decompiled-Scripts/blob/master/decompiled_scripts/freemode.c) e a [referência comunitária do apto. 30](https://github.com/MightyDetail/docker-fivem/blob/master/database.sql#L497) para chegada. Somar 1 m ao piso para o centro do personagem. A orientação de 70° é estimada. A correspondência com a chegada exata do Online aguarda confirmação.
- [x] Validar oferta, compra, acesso, revenda, migração da chegada e recuperação nos dois andares. O script de regressão aprovou 1.224 verificações. Builds Legacy e Enhanced e DLL de debug com SHA-256 `273A42EC707E024C39A045313F0AB8F0E62B7F0A9241E1706EFCCE5990B6AB8D`. Conferidos os sete registros e imagens anteriores, os arquivos do catálogo nas duas edições e a extração de `artifacts/LS-Real-Estate-Integrity30-Legacy.zip`. O pacote contém DLL, catálogo e oito fachadas.

## Privacidade residencial em 30/12/2026

- [x] Filtrar NPCs ambientes e de cenário pelo interior carregado e pelo interior do jogador na chegada e durante a visita. Registrar o resultado em `startup.log`. A origem do NPC relatado permanece desconhecida.
- [x] Validar os filtros de proteção e isolamento da rua. O script aprovou 1.233 verificações. Builds Legacy, Enhanced, debug e DLL extraída de `artifacts/LS-Real-Estate-Privacy-Legacy.zip` com SHA-256 `6E753465FE2F9CE3F2E3B47F4B6F40AE67DAFAE10C037A15386CDA373D25BD67`.
- [x] No Legacy, entrar pela rua e pelo F7, observar os dois andares e conferir o log se aparecer algum NPC.

## Evidências anteriores do piloto

Em 29/12, o piloto aguardava validação no jogo. A verificação dos pontos no Enhanced continua separada. A publicação foi aprovada na continuação de 30/12.

- `scripts/Validate-Startup.ps1` aprovou 1.179 verificações. Os testes cobrem as coordenadas e a persistência de calibração, o descarte no editor, a troca de médico, o isolamento da carteira e a leitura de catálogos antigos.
- `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` concluíram sem erros. Houve avisos de cache ProjectData e NU1900 do NuGet. As DLLs das duas edições e `debug/LumenSante.dll` têm SHA-256 `9F8C3B20E9EA7DD119F46967676DF9A76C7A6AEB3452B1B40306763719B6F04A`.
- Catálogo dos dois pacotes com SHA-256 `9FE98ED5FF678181A661E09C82A58251C8896875845D6AC3A62A65958BC15842`. Os sete registros foram comparados com o ZIP anterior e as sete fotos foram verificadas por hash. Nenhum pacote inclui ScriptHookVDotNet3.dll. Atualização incremental do Legacy em `artifacts/LS-Real-Estate-High-End-Legacy.zip`.
- Links locais conferidos sem `scripts/Validate-Docs.ps1`, ausente no projeto.

## Entrega final de 30/12/2026

Implementação conjunta em `624903b`. O usuário pediu o encerramento das três milestones após os ajustes dos marcadores e das logos. As marcações de aceite não indicam observação individual de cada cenário. O ambiente de jogo identificado foi GTA V Legacy. A validação no Enhanced ficou restrita ao build e à inspeção do pacote. As fachadas de Integrity Way e Wild Oats são ilustrações provisórias.

- `scripts/Validate-Startup.ps1` aprovou 1.249 verificações. Builds Legacy e Enhanced concluídos.
- `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -Edition Enhanced -OutputDir release` gerou `release/LumenSante.dll` e `release/LumenSante.zip`. O pacote Legacy está em `artifacts/LS-Real-Estate-Final-Legacy.zip`.
- Os dois ZIPs foram extraídos e conferidos. Cada um contém 72 arquivos, incluindo as duas logos e nove fachadas, sem a DLL de referência. SHA-256 da DLL final em ambas as edições e em debug `FA183E00C4B1555A3676274336E1197D868264025CE14BFEA4FBDDB55D3DC137`.
- Links e índices locais verificados sem `scripts/Validate-Docs.ps1`, ausente no repositório.
