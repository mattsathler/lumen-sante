# Experimento HTML/CSS do celular

Abra `index.html` em um navegador para revisar a composição 360 × 700 e navegar por Perfil, Horário e Ajuda. A prévia usa `wallpaper.png` diretamente; o horário e a data usam o relógio local do computador.

`wallpaper.png` é a arte de origem mantida pelo usuário. `scripts/Export-PhoneArtwork.ps1` não altera esse arquivo: gera `home-apps.png`, `dock.png`, `status-icons.png`, `cursor.png` e duas cópias 360 × 700 do wallpaper (`wallpaper-home-overlay.png` e `wallpaper-app-overlay.png`). Os overlays preservam o wallpaper inteiro. O renderizador C# desenha os textos das páginas, os relógios e o indicador inferior como sprites transparentes sobre as camadas visuais.

O HTML/CSS serve para a prévia e para gerar camadas estáticas; o plugin mantém páginas, relógio, entradas, dados e hit testing em C#. Não há navegador no runtime, OIV, CEF ou WebView2.
