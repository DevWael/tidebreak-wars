# Lines that are still missing

Written by `gaps.py`; do not change it by hand.

| Language | There | Missing |
|---|---|---|
| English | 888 of 922 | 34 |
| Arabic | 891 of 922 | 31 |
| Spanish | 883 of 922 | 39 |
| Portuguese (Brazil) | 870 of 922 | 52 |
| Turkish | 889 of 922 | 33 |
| Chinese | 922 of 922 | 0 |

**Blocked** means that the sound tool refused the recording. It refuses whole groups, so harmless lines such as "Low water." are among them. **Failed** means that the tool broke off, and the same words can be tried again. What to do with each: `README.md` in this folder.

## Missing in more than one language

These are the ones to look at first: one change helps several languages.

| Lines | Languages |
|---|---|
| `v_infantry_attack` | English, Arabic, Portuguese (Brazil), Turkish |
| `v_infantry_retreat` | English, Arabic, Spanish, Portuguese (Brazil) |
| `v_redfoot_move` | Arabic, Spanish, Portuguese (Brazil), Turkish |
| `v_hover_select` | Arabic, Portuguese (Brazil), Turkish |
| `v_redfoot_attack` | English, Arabic, Portuguese (Brazil) |
| `v_russia_attack` | English, Portuguese (Brazil) |

## English: 34

### France, announcer

| File | Words | Reason |
|---|---|---|
| `a_france_bad_place0` | We can't build there. | blocked |
| `a_france_ebb0` | Low water. | blocked |
| `a_france_flood0` | High water. | blocked |
| `a_france_job_cancelled0` | Cancelled. | blocked |
| `a_france_ready0` | Building ready. | blocked |
| `a_france_repair_start0` | Repairing. | blocked |
| `a_france_sold0` | Building sold. | blocked |

### Egypt, unit

| File | Words | Reason |
|---|---|---|
| `v_egypt_retreat0` | Back, all of you! Together! | blocked |
| `v_egypt_retreat1` | We go home. The food is hot. | blocked |

### Germany, unit

| File | Words | Reason |
|---|---|---|
| `v_germany_retreat0` | Back, in the right order. | failed |
| `v_germany_retreat1` | A short maintenance break! | failed |

### Infantry, unit

| File | Words | Reason |
|---|---|---|
| `v_infantry_attack0` | Light them up! | blocked |
| `v_infantry_attack1` | Pick your targets! | blocked |
| `v_infantry_attack2` | Give them the whole magazine! | blocked |
| `v_infantry_attack3` | Contact! Engage! | blocked |
| `v_infantry_attack4` | Short bursts, long faces! | blocked |
| `v_infantry_retreat0` | Fall back! Fall back! | blocked |
| `v_infantry_retreat1` | Live to march again! | blocked |
| `v_infantry_retreat2` | Back to dry land! | blocked |

### North-korea, unit

| File | Words | Reason |
|---|---|---|
| `v_north-korea_retreat0` | Back into the fog! | blocked |
| `v_north-korea_retreat1` | Like we were never there. | blocked |

### Redfoot, unit

| File | Words | Reason |
|---|---|---|
| `v_redfoot_attack0` | Fire, comrades! | blocked |
| `v_redfoot_attack1` | Send them swimming! | blocked |
| `v_redfoot_attack2` | All together now! | blocked |
| `v_redfoot_attack3` | Show them the door! | blocked |
| `v_redfoot_attack4` | Loud and proud! | blocked |

### Russia, unit

| File | Words | Reason |
|---|---|---|
| `v_russia_attack0` | All of it! Now! | blocked |
| `v_russia_attack1` | Say hello from us! | blocked |
| `v_russia_attack2` | Fire along the whole line! | blocked |

### Ship, unit

| File | Words | Reason |
|---|---|---|
| `v_ship_select0` | All hands ready. Go ahead. | blocked |
| `v_ship_select1` | Kettle's on. Guns, too. | blocked |
| `v_ship_select2` | Listening on all frequencies. | blocked |
| `v_ship_select3` | The sea is patient. Barely. | blocked |
| `v_ship_select4` | Bridge here. Do tell. | blocked |

## Arabic: 31

### Engineer, unit

| File | Words | Reason |
|---|---|---|
| `v_engineer_move0` | انتبهوا للعُدّة. | failed |
| `v_engineer_move1` | الحِمل الثقيل علينا. | failed |
| `v_engineer_move2` | في الطريق. ببطء. | failed |
| `v_engineer_move3` | احذروا الأسلاك. | failed |
| `v_engineer_move4` | أبعدوا الرصاص عنا. | failed |

### Hover, unit

| File | Words | Reason |
|---|---|---|
| `v_hover_select0` | المراوح تدور! إلى أين؟ | blocked |
| `v_hover_select1` | هل ذكر أحدكم السرعة؟ | blocked |
| `v_hover_select2` | أطفو، والملل يقتلني! | blocked |
| `v_hover_select3` | ناديتني؟ أنا هنا! | blocked |
| `v_hover_select4` | المراوح ساخنة، وتسريحتي رائعة! | blocked |

### Infantry, unit

| File | Words | Reason |
|---|---|---|
| `v_infantry_attack0` | أمطروهم بالرصاص! | blocked |
| `v_infantry_attack1` | اختاروا أهدافكم! | blocked |
| `v_infantry_attack2` | أفرغوا المخازن فيهم! | blocked |
| `v_infantry_attack3` | العدو أمامنا! اشتبكوا! | blocked |
| `v_infantry_attack4` | رشقات قصيرة، وندم طويل! | blocked |
| `v_infantry_retreat0` | تراجعوا! تراجعوا! | blocked |
| `v_infantry_retreat1` | نعيش لنمشي من جديد! | blocked |
| `v_infantry_retreat2` | عودوا إلى اليابسة! | blocked |

### Redfoot, unit

| File | Words | Reason |
|---|---|---|
| `v_redfoot_attack0` | نار يا رفاق! | blocked |
| `v_redfoot_attack1` | علّموهم السباحة! | blocked |
| `v_redfoot_attack2` | كلنا معًا الآن! | blocked |
| `v_redfoot_attack3` | دلّوهم على الباب! | blocked |
| `v_redfoot_attack4` | غنّوها عاليًا يا رفاق! | blocked |
| `v_redfoot_move0` | إلى الأمام، معًا! | blocked |
| `v_redfoot_move1` | الصف كله يتحرك. | blocked |
| `v_redfoot_move2` | نمشي ونغنّي. | blocked |
| `v_redfoot_move3` | مشينا أبعد من هذا. | blocked |
| `v_redfoot_move4` | من وادٍ إلى وادٍ. | blocked |

### Ukraine, unit

| File | Words | Reason |
|---|---|---|
| `v_ukraine_attack0` | هدية صغيرة منا! | blocked |
| `v_ukraine_attack1` | اضربوا حيث يوجع! | blocked |
| `v_ukraine_attack2` | ما أبطأكم أيها الكبار! | blocked |

## Spanish: 39

### Iran, announcer

| File | Words | Reason |
|---|---|---|
| `a_iran_air_lost0` | Aeronave perdida. | failed |
| `a_iran_building_lost0` | Edificio perdido. | failed |
| `a_iran_captured0` | Edificio capturado. | failed |
| `a_iran_ice_broken0` | El hielo se tragó un vehículo. | failed |
| `a_iran_sea_stopped0` | Edificio inundado. | failed |
| `a_iran_ship_lost0` | Barco perdido. | failed |
| `a_iran_special_ready0` | Unidad especial lista. | failed |
| `a_iran_strike_stopped0` | Arma enemiga interceptada. | failed |
| `a_iran_tank_drowned0` | El mar se llevó un vehículo. | failed |
| `a_iran_unit_lost0` | Unidad perdida. | failed |
| `a_iran_vent_taken0` | Fumarola capturada. | failed |
| `a_iran_vent_taken1` | La fumarola es nuestra. | failed |
| `a_iran_victory0` | ¡Victoria! Recuerden esta mañana. | failed |
| `a_iran_winning0` | ¡Estamos por ganar! | failed |

### Hover, unit

| File | Words | Reason |
|---|---|---|
| `v_hover_attack0` | ¡Ya calenté las armas! | blocked |
| `v_hover_attack1` | ¡Ya perdiste, grandulón! | blocked |
| `v_hover_attack2` | ¡Pego y me voy! | blocked |
| `v_hover_attack3` | ¡A molestar a los grandes! | blocked |
| `v_hover_attack4` | ¡Uy, ese es mío! | blocked |

### Infantry, unit

| File | Words | Reason |
|---|---|---|
| `v_infantry_retreat0` | ¡Repliegue! ¡Repliegue! | blocked |
| `v_infantry_retreat1` | ¡Hoy corremos, mañana marchamos! | blocked |
| `v_infantry_retreat2` | ¡A tierra seca! | blocked |

### Pilot, unit

| File | Words | Reason |
|---|---|---|
| `v_pilot_move0` | Virando ya. | blocked |
| `v_pilot_move1` | En rumbo y a tiempo. | blocked |
| `v_pilot_move2` | ¡A toda potencia! | blocked |
| `v_pilot_move3` | Allá nos vemos. | blocked |
| `v_pilot_move4` | Por encima del mal tiempo. | blocked |

### Redfoot, unit

| File | Words | Reason |
|---|---|---|
| `v_redfoot_move0` | ¡Adelante, todos juntos! | blocked |
| `v_redfoot_move1` | Toda la línea avanza. | blocked |
| `v_redfoot_move2` | Marchamos cantando. | blocked |
| `v_redfoot_move3` | Peores caminatas hemos hecho. | blocked |
| `v_redfoot_move4` | Un valle a la vez. | blocked |

### Russia, unit

| File | Words | Reason |
|---|---|---|
| `v_russia_select0` | Aquí estamos. Con eso basta. | failed |
| `v_russia_select1` | Hace frío. Bien. | failed |
| `v_russia_select2` | Respuesta corta. Sí. | failed |
| `v_russia_select3` | Ya dormimos. Ahora, a trabajar. | failed |

### Tank, unit

| File | Words | Reason |
|---|---|---|
| `v_tank_retreat0` | Voy en reversa. No me gusta. | failed |
| `v_tank_retreat1` | ¡Reversa! ¿Dónde está la reversa? | failed |
| `v_tank_retreat2` | Nos vamos, pero sin dar la espalda. | failed |

## Portuguese (Brazil): 52

### China, announcer

| File | Words | Reason |
|---|---|---|
| `a_china_air_raid0` | Ataque aéreo! | blocked |
| `a_china_attacked0` | Unidade sob ataque. | blocked |
| `a_china_base_attacked0` | Estão atacando nossa base! | blocked |
| `a_china_command_lost0` | Perdemos o QG! | blocked |
| `a_china_hq_danger0` | QG em perigo! | blocked |
| `a_china_vent_lost0` | Perdemos um gêiser! | blocked |
| `a_china_vent_lost1` | Tomaram nosso gêiser! | blocked |
| `a_china_vent_threat0` | Inimigo no gêiser! | blocked |

### Egypt, announcer

| File | Words | Reason |
|---|---|---|
| `a_egypt_capturing0` | Estão tomando nosso prédio! | blocked |
| `a_egypt_enemy_power0` | Alerta. O inimigo tem uma superarma. | blocked |
| `a_egypt_enemy_ready0` | Alerta. Superarma inimiga pronta. | blocked |
| `a_egypt_hacked0` | Hackearam nosso prédio! | blocked |
| `a_egypt_strike0` | Impacto iminente! | blocked |
| `a_egypt_submarine0` | Submarino inimigo! | blocked |

### North-korea, announcer

| File | Words | Reason |
|---|---|---|
| `a_north-korea_air_raid0` | Ataque aéreo! | failed |
| `a_north-korea_attacked0` | Unidade sob ataque. | failed |
| `a_north-korea_base_attacked0` | Estão atacando nossa base! | failed |
| `a_north-korea_command_lost0` | Perdemos o QG! | failed |
| `a_north-korea_hq_danger0` | QG em perigo! | failed |
| `a_north-korea_vent_lost0` | Perdemos um gêiser! | failed |
| `a_north-korea_vent_lost1` | Tomaram nosso gêiser! | failed |
| `a_north-korea_vent_threat0` | Inimigo no gêiser! | failed |

### Egypt, unit

| File | Words | Reason |
|---|---|---|
| `v_egypt_select0` | Isso a gente já fez antes. | blocked |
| `v_egypt_select1` | Sete mil anos de prática. | blocked |
| `v_egypt_select2` | O chá tá servido. Fala. | blocked |
| `v_egypt_select3` | Bom dia! Quem a gente empurra hoje? | blocked |

### Hover, unit

| File | Words | Reason |
|---|---|---|
| `v_hover_select0` | Turbina ligada! Pra onde? | blocked |
| `v_hover_select1` | Alguém falou em velocidade? | blocked |
| `v_hover_select2` | Flutuando e morrendo de tédio! | blocked |
| `v_hover_select3` | Chamou? Cheguei! | blocked |
| `v_hover_select4` | Turbina quente, cabelo impecável! | blocked |

### Infantry, unit

| File | Words | Reason |
|---|---|---|
| `v_infantry_attack0` | Senta o dedo! | blocked |
| `v_infantry_attack1` | Cada um pega o seu! | blocked |
| `v_infantry_attack2` | Descarrega o pente! | blocked |
| `v_infantry_attack3` | Contato! Fogo! | blocked |
| `v_infantry_attack4` | Rajada curta, cara feia! | blocked |
| `v_infantry_retreat0` | Recuar! Recuar! | failed |
| `v_infantry_retreat1` | Hoje corre, amanhã marcha! | failed |
| `v_infantry_retreat2` | De volta pro seco! | failed |

### Redfoot, unit

| File | Words | Reason |
|---|---|---|
| `v_redfoot_attack0` | Fogo, camaradas! | blocked |
| `v_redfoot_attack1` | Bota eles pra nadar! | blocked |
| `v_redfoot_attack2` | Agora, todos de uma vez! | blocked |
| `v_redfoot_attack3` | A porta da rua é logo ali! | blocked |
| `v_redfoot_attack4` | Acordem a vizinhança! | blocked |
| `v_redfoot_move0` | Em frente, todos juntos! | blocked |
| `v_redfoot_move1` | Anda um, anda todo mundo! | blocked |
| `v_redfoot_move2` | A gente marcha e ainda canta. | blocked |
| `v_redfoot_move3` | Já andamos mais que isso. | blocked |
| `v_redfoot_move4` | Um vale de cada vez. | blocked |

### Russia, unit

| File | Words | Reason |
|---|---|---|
| `v_russia_attack0` | Tudo! Agora! | blocked |
| `v_russia_attack1` | Um abraço nosso! | blocked |
| `v_russia_attack2` | Fogo na linha toda! | blocked |

## Turkish: 33

### Iran, announcer

| File | Words | Reason |
|---|---|---|
| `a_iran_attacked0` | Birliğimiz ateş altında. | failed |
| `a_iran_base_attacked0` | Üssümüze saldırıyorlar! | failed |
| `a_iran_command_lost0` | Karargâh düştü! | failed |
| `a_iran_hq_danger0` | Karargâh tehlikede! | failed |
| `a_iran_losing0` | Düşman kazanmak üzere! | failed |
| `a_iran_vent_lost0` | Kaynağı kaptırdık! | failed |
| `a_iran_vent_lost1` | Kaynağımızı kaptılar! | failed |
| `a_iran_vent_threat0` | Kaynakta düşman var! | failed |

### Ukraine, announcer

| File | Words | Reason |
|---|---|---|
| `a_ukraine_air_raid0` | Düşman uçakları! | blocked |
| `a_ukraine_capturing0` | Binamızı ele geçiriyorlar! | blocked |
| `a_ukraine_enemy_power0` | Dikkat. Düşman süper silah kurdu. | blocked |
| `a_ukraine_enemy_ready0` | Dikkat. Düşmanın süper silahı hazır. | blocked |
| `a_ukraine_hacked0` | Binamızı hacklediler! | blocked |
| `a_ukraine_strike0` | Vuruş geliyor! Kaçın! | blocked |
| `a_ukraine_submarine0` | Düşman denizaltısı! | blocked |

### China, unit

| File | Words | Reason |
|---|---|---|
| `v_china_retreat0` | Geri adım da adımdır. | unclear, then blocked |

### Drone, unit

| File | Words | Reason |
|---|---|---|
| `v_drone_retreat0` | Sinyal gidiyor! | unclear, then blocked |

### Hover, unit

| File | Words | Reason |
|---|---|---|
| `v_hover_select0` | Pervaneler döndü! Nereye? | blocked |
| `v_hover_select1` | Biri hız mı dedi? | blocked |
| `v_hover_select2` | Havadayım ve sıkılıyorum! | blocked |
| `v_hover_select3` | Çağırdınız, geldim bile! | blocked |
| `v_hover_select4` | Pervaneyle fön çektim, hazırım! | blocked |

### Infantry, unit

| File | Words | Reason |
|---|---|---|
| `v_infantry_attack0` | Ateş serbest! | blocked |
| `v_infantry_attack1` | Herkes hedefini seçsin! | blocked |
| `v_infantry_attack2` | Boşaltın şarjörü! | blocked |
| `v_infantry_attack3` | Temas var! Ateş! | blocked |
| `v_infantry_attack4` | Kısa kısa atın, uzun etmeyin! | blocked |

### Redfoot, unit

| File | Words | Reason |
|---|---|---|
| `v_redfoot_move0` | Omuz omuza, ileri! | blocked |
| `v_redfoot_move1` | Biri yürürse hepsi yürür. | blocked |
| `v_redfoot_move2` | Hem yürür, hem türkü söyleriz. | blocked |
| `v_redfoot_move3` | Biz ne yollar yürüdük. | blocked |
| `v_redfoot_move4` | Dere tepe gideriz, acele yok. | blocked |

### Redpilot, unit

| File | Words | Reason |
|---|---|---|
| `v_redpilot_move2` | Tırmanıyorum. | unclear, then blocked |
