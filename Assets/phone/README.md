# Experimento HTML/CSS do celular

Abra `index.html` em um navegador para revisar a composição 360 × 700 e navegar por Perfil, Horário e Ajuda. A prévia não lê os dados do GTA. Horário usa o relógio local do computador, como o plugin atual.

`scripts/Export-PhoneArtwork.ps1` executa Edge headless para gerar `wallpaper.png` com a composição CSS, sem controles ou textos. O navegador só é usado durante a geração. A imagem é incluída pelo build do plugin e instalada junto aos assets existentes; não exige OIV, CEF ou WebView2 no jogo.

Nesta experiência, somente o papel de parede é produzido pelo CSS. Os ícones, status, páginas, texto e hit testing no GTA continuam desenhados/controlados por C#. Alterar o layout HTML não altera automaticamente o layout C#; ainda não é um renderizador de HTML ao vivo. O fundo nativo é usado se a imagem não carregar.

A arte usa apenas CSS criado no projeto e fontes do sistema. Não contém assets da referência LB Phone.
