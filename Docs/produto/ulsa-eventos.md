# Eventos semanais da ULSA

O [catálogo incorporado](ulsa-eventos.json) contém vinte eventos distintos para cada especialização. Títulos e resumos descrevem tópicos clínicos próprios do curso; locais incluem hospitais, o Anexo ULSA de Marathon Avenue, hotéis e espaços abertos de apresentação.

Uma matrícula ativa recebe uma oferta por semana de calendário. A oferta e seu horário são reconstruídos deterministicamente usando o curso e a semana, então reload não troca o evento. As ofertas rodam pelos vinte registros e podem repetir depois do ciclo. A hora é sempre fora dos blocos 08h–12h e 13h–17h; o início fica entre 18h e 22h e a duração entre uma e quatro horas, terminando até 23h. O ponto presencial aceita entrada até trinta minutos antes e depois da hora indicada.

O app ULSA exibe curso, resumo, local, horário, duração e preço na aba Eventos da navegação principal. O blip de coração relacionado à saúde (`HealthHeart`) aparece no mapa e no minimapa 24 horas antes do início e permanece até a oferta expirar. No local, a pé e com a interface fechada, pressione E após conferir o custo exibido. Não há teletransporte, app durante a atividade, minigame, NPC palestrante ou interior jogável. Evento concluído aumenta uma vez o rating; frequência curricular não muda. Evento pago debita a carteira Maze Bank do médico ativo ao começar; a interrupção registra o reembolso idempotente e consome a oferta semanal.

O celular envia um aviso 30 minutos antes do início e outro no horário do evento. Tocar no aviso abre a aba Eventos do app ULSA.

Os preços variam por ocorrência entre grátis e $50–$500 em intervalos de $50. O valor permanece igual após reload. Oferta ignorada expira sem custo nem rating e não é gravada como participação.

## Coordenadas iniciais

Os pontos em `ulsa-eventos.json` são posições candidatas próximas às entradas ou áreas externas. As coordenadas dos hospitais seguem o mapa de [Game Atlas](https://www.gamesatlas.io/gta-5/locations/hospitals/); a lista de locais inclui o [Anexo ULSA de Marathon Avenue](https://thegta.wiki/wiki/university-of-san-andreas-los-santos/) e hotéis do mapa de [GTAHowTo](https://gtahowto.com/gta5/maps/los-santos). As posições de palco da Vinewood Bowl e do Sisyphus Theater são referências de [GTA5 Photography](https://gta5.photography/manuals/teleporting). Todos os pontos continuam aguardando conferência a pé no GTA V Enhanced; ajuste com F7 e Ctrl+Shift+F9 se a entrada acessível ficar fora do raio.
