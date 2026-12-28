# Material Icons

Os menus LemonUI usam 32 ícones incorporados à DLL como recursos `Menu.*.png`. O componente `MenuIcons` converte a transparência de cada desenho em uma máscara branca RGBA8 de 64 × 64 e aplica a cor do estado da linha em `LeftBadge`. O Ride4U continua lendo seus quatro arquivos da pasta de assets. A licença acompanha os pacotes Legacy e Enhanced.

## Histórico dos arquivos e do renderer anterior

Ícones do Google, versão filled, com as origens abaixo. Exibidos diretamente sobre os painéis escuros; não usam quadrados brancos. Os PNGs foram recodificados para RGBA de 8 bits por canal (32 bits por pixel) e dimensões em potência de dois, preservando desenho e transparência. O tamanho em tela é definido pela HUD. O original `add` em escala de cinza de 1 bit provocou falha fatal na criação da textura pelo ScriptHookV Enhanced; `tune` também usava esse formato. A HUD ainda decodifica e normaliza os arquivos em cache antes de chamar CustomSprite, inclusive se o usuário instalar assets antigos.

Fonte: https://github.com/google/material-design-icons/tree/3.0.1

Padrão de origem: `<categoria>/drawable-xxxhdpi/ic_<nome>_white_48dp.png`.

- navigation: chevron_left, chevron_right, arrow_back, unfold_more, check, close.
- hardware: keyboard_return.
- image: brush, palette, tune, style.
- action: face, accessibility.
- social: person.
- content: add.

Licença Apache 2.0 preservada em `LICENSE`. Os PNGs locais foram renomeados para os nomes dos ícones. Importados em 13/12/2026.

Complementos importados do repositório oficial `master/png`, em preto, usados como máscaras de alfa nos badges (a cor branca/âmbar é aplicada ao compor o badge):

- `content/content_cut/materialicons/48dp/2x/baseline_content_cut_black_48dp.png`: tesoura para cabelo, cor e luzes.
- `places/checkroom/materialicons/24dp/2x/baseline_checkroom_black_24dp.png`: cabide para camisas/coletes/jaquetas e suas texturas.
- `maps/directions_walk/materialicons/24dp/2x/baseline_directions_walk_black_24dp.png`: caminhada para calçado e suas texturas.
- `maps/directions_car/materialicons/24dp/2x/baseline_directions_car_black_24dp.png`: carro para a ação de chamar o veículo ativo.

Esses complementos também são recodificados em RGBA8. Os badges são gerados em cache pelo plugin com cantos suavizados e fundo semitransparente; arquivos originais não são alterados para variar a cor de ações destrutivas.

Ampliação dos menus em 13/12/2026: 23 ícones adicionais, totalizando 41 PNGs. Origem dos brancos: tag 3.0.1, padrão `<categoria>/drawable-xxxhdpi/ic_<nome>_white_48dp.png`:

- action: check_circle, delete, exit_to_app, history, supervisor_account, visibility, verified_user, watch_later, work.
- image: edit, grain, healing, texture, wb_sunny.
- social: people, person_add, school.
- av: hearing, play_arrow.
- hardware: watch.
- places: fitness_center.
- maps: local_offer.
- editor: format_paint usa `master/png/editor/format_paint/materialicons/24dp/2x/baseline_format_paint_black_24dp.png` como máscara de alfa.

Botões e trilhos/cursor dos sliders são componentes próprios gerados em cache, não downloads de ícones.

O Ride4U usa `directions_car` e os ícones `shopping_cart`, `build` e `account_balance_wallet` do [Google Material Icons](https://github.com/google/material-design-icons/tree/master/png/action), versão filled, 48dp/2x. Os três novos PNGs são máscaras para a composição da tela em GDI+.
