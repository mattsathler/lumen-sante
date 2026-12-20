# Ride4U

Ride4U é o aplicativo de compra e gestão da frota do médico. Ele usa o Maze Bank próprio do médico e não acessa dinheiro nem veículos de Michael.

## No aplicativo

Na Loja, as abas **Carros Usados**, **Carros Novos** e **Motos** filtram o catálogo. Motos inclui ofertas novas e usadas. Na Frota, Buscar não envia motorista se o veículo selecionado já estiver a até 75 metros do médico. As oficinas de Los Santos e Sandy Shores aparecem no mapa e no minimapa durante uma sessão ativa.

O Ride4U mostra confirmações, recibos e avisos de saldo em janelas modais. Voltar cancela a confirmação sem alterar a frota ou o saldo. O celular recebe [pushes](../auditorias/push-apps.md) para atualizações posteriores, como a chegada do veículo e o fim do reparo.

- Na **Loja**, escolha uma oferta e toque em **Comprar**. A compra confirmada entra na frota sem aparecer automaticamente no mundo.
- Na **Frota**, selecione um veículo para ver seus serviços na Oficina. Toque em **Buscar** para chamar o ativo com motorista ou recuperá-lo gratuitamente em caso de perda ou destruição. Para trocar, desocupe o atual e toque em **Usar** no outro veículo. O anterior fica guardado e o motorista traz o escolhido. Aguarde a entrega antes de solicitar outra. **Vender** exige confirmação e outro veículo elegível na garagem.
- Em **Oficina**, a tela **Serviços** mostra motor e carroceria. **Reparar** exige que o veículo ativo esteja na oficina com o médico a pé. Para os demais veículos, o pedido é remoto. Ao fim do prazo, o veículo retorna ao local salvo ou permanece na frota se nunca tiver sido usado.

## Catálogo v1

Os modelos indisponíveis no runtime são ocultados. Os preços são valores fixos por oferta.

| Modelo | Novo | Usado |
|---|---:|---:|
| Blista | $18.000 | $11.200 |
| Asea | $16.500 | — |
| Dilettante | $22.500 | — |
| Primo | $21.500 | $12.800 |
| Prairie | $28.000 | — |
| Stanier | $32.000 | — |
| Tailgater | $52.000 | $36.000 |
| Fugitive | $48.000 | — |
| Oracle | $61.000 | — |
| Felon | $65.000 | — |
| Sentinel | $57.000 | $39.000 |
| Zion | $49.000 | — |
| Buffalo | $68.000 | — |
| Sultan | $92.000 | $62.000 |
| Kuruma | $108.000 | — |
| Comet | $145.000 | — |
| Ninef | $168.000 | — |
| Carbonizzare | $185.000 | — |
| Bati | $28.000 | $17.900 |
| Akuma | $24.000 | — |
| Sanchez | $16.500 | $10.400 |
| Double | $22.000 | — |
| Vader | $19.500 | — |
| Faggio | $11.000 | — |

As ofertas usadas começam com motor em 61% e carroceria em 74%. Reparos custam $250 e levam de 1 a 6 horas ingame. A duração é estável para cada comando e não avança o relógio.

O crédito de venda usa 40% do preço novo do modelo, ajustado pela média da saúde do motor e carroceria. Modificações não aumentam o valor. A cobrança de um serviço é devolvida se a ordem for interrompida antes de começar.

## Limites e validação

A aba Modificar está suspensa. Os pontos configurados são La Mesa, em Los Santos, e East Joshua Road, em Sandy Shores; posição e raio permanecem sujeitos à confirmação no GTA V Enhanced.

Build local confirma a compilação do plugin, mas não substitui a validação no jogo de layout, localização e comportamento dos natives.
