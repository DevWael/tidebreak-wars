# Rivals

The page RIVALS shows the ten commanders and how it stands between each of them and the player. One press on a portrait starts that match.

![The page](../design/shots/rivals-page.jpg)

## What a card says

| Seen | It means |
| --- | --- |
| Cold blue light | Not met yet. Nothing is locked |
| REVENGE!, fire around the card | He lost the last match. Whoever lost last also speaks first, before the mouse is on anybody |
| The face | Sad: he lost the last match. Glad: he won it |
| Blue and red number | Wins of the player and of the rival. Who leads has the large number, the colour of the corner and of the edge |
| Four stars | The highest level at which the player has beaten him alone |

Everything is counted from the record (`src/Record/Rivalry.cs`), so there is no second file. Level and switch belong to this page, the country is the one of the usual match. All three are kept.

## The match of each rival

The last columns of `data/game/rivals.csv`, read by `src/Rules/RivalMatch.cs`. Everything else is as in the first match of a new player. All maps are big ones, and both start near each other.

| Rival | Match | Why |
| --- | --- | --- |
| Loretta Tarbrook | Storm Coast, high water | She likes open water and aircraft |
| Solène Courvallon | Storm Coast, dusk | White cliffs, long guns, and an evening |
| Henning Brinkwerth | Salt Coast, low water | A dry white plain for his tanks |
| Sarmad Tanoli | Great Delta, very slow sea | He is in no hurry |
| Nazar Stepovenko | Salt Coast, sandstorms | Fast ground, and gone before one sees him |
| Gleb Zalivnov | Northern Fjords, snow | He keeps to the road |
| Qiao Ruolan | Amber Estuary, unlimited money | Each of her waves is larger than the last |
| Hatem Elgisrawy | Great Delta, fast sea | He moves when the water moves |
| Ryu Hae-sol | Coral Isles, king of the harbour | Ships, and a harbour that is hers |
| Golnar Karvandi | Ember Island, night | Small stings in the dark |
