# Auditoria de notificações dos aplicativos

Revisão de 19/12/2026. Cada aplicativo mostra avisos, confirmações e resultados imediatos em modais. Voltar cancela a ação ou dispensa o aviso. Toques e rolagem ficam bloqueados na tela de fundo. O celular preserva os pushes para atualizações em segundo plano.

| Origem | Quando o celular envia push | Destino ao tocar |
|---|---|---|
| Ride4U | Conciliação posterior de compra ou venda pendente | Frota ou Loja |
| Ride4U | Chegada ou interrupção da entrega e destruição | Frota |
| Ride4U | Reembolso de serviço | Oficina |
| Ride4U | Veículo liberado após a oficina | Frota |
| Maze Bank | Ajuste de teste recusado no F6 | Extrato |
| ULSA | Presença, resultado de prova, reprovação ou conclusão | Agenda, curso, catálogo ou histórico |
| ULSA | Inscrição recusada, conclusão ou interrupção de evento e situação do reembolso | Eventos |

O Ride4U inclui o valor no recibo. O Maze Bank mantém a movimentação no extrato sem repetir o recibo. Os lembretes de aulas, provas e eventos e o aviso de falta usam a fila existente. O ajuste de saldo pelo F6 atualiza o valor no menu sem enviar um push por clique.

## Limites e verificação

A central mantém até 50 avisos ativos na sessão. Ao trocar de médico, a sessão anterior é descartada. Os avisos de processos em segundo plano destinados a outro médico não são publicados na sessão atual. Diagnósticos, ferramentas de teste e falhas de inicialização ainda podem usar o HUD nativo.

`scripts/Validate-Startup.ps1` cobre cancelamento, bloqueio da tela de fundo, recibos de compra e venda, erros bancários, matrícula, isolamento entre médicos e liberação da oficina no prazo. O simulador não valida a apresentação no GTA.

- [ ] Conferir som, banner e central com o celular aberto e fechado.
- [ ] Comprar, vender e chamar um veículo. Conferir os valores, os destinos e a ausência de avisos duplicados do GTA.
- [ ] Verificar o retorno da oficina e o fluxo de aula, prova e evento dentro do jogo.
