# Open matches: play with people you do not know

Anybody can join an open match without a code. There is no account and no server of ours. The task: [next/open-matches.md](next/open-matches.md). Friends with a code: [far-friends.md](far-friends.md).

![The list of open matches](../design/shots/open-list.jpg)

## For the player

**To join:** PLAY TOGETHER shows *Open matches* below the matches near you. One press joins. Then choose an army that a computer leads.

- Each row has the coast, the host, how many people and computers play, and how long. Three small strokes say how quick the way is: three good, two fair, one slow.
- The quickest ways stand first. Full matches and other versions are not shown.

![Who joins chooses an army](../design/shots/open-armies.jpg)

**To open one:** at the foot of your table is the key *Who may join*. Press it until it says **Everybody**, then START. You need nobody: computers take the free armies, and whoever comes later takes one from them. The match stays in the list as long as a computer leads an army.

- **Others may watch** is the eye beside it. It is crossed out until you press it. Whoever has watched for a minute gets no army.
- **To send somebody away:** press the cross at his name, and press again. He does not come back into this match.

**The first time** the page asks once, host and guest: *Strangers will see your internet address.* Without a yes, nobody is looked for.

![The question before the first time](../design/shots/open-question.jpg)

**In the match:**

- Pause and speed belong to the host.
- There is no chat and no drawing, only the signs on the map, a few at a time.
- Without an order for two minutes, a computer leads your army. One press takes it back.
- You see nothing of the battle before you have chosen an army. Later you only get another one of the same side.
- When you leave, a computer leads on. When the host leaves, the match goes on with another host and stays in the list.

## Try it with one friend, ten minutes

No test here could reach the real phone book or a real stranger. This does. You need the same version, two houses, no VPN. Do it from house to house first. If that works, do it again with a phone as the network of your friend: that is the hardest case, and with some phones it cannot work.

1. **You:** PLAY TOGETHER, OPEN A MATCH, press *Who may join* until it says Everybody, OK, START.
2. **Friend, two minutes later:** PLAY TOGETHER, *Open matches*, Show, OK. Your match should stand there within 20 seconds. Write down how long it took, and how many strokes it has. Nothing after a minute? Stop here, and both send the file below.
3. **Friend:** one press, then choose an army. He should play within half a minute. Your match must not stop meanwhile.
4. **You:** press P. It pauses for both. **Friend:** press P. Nothing should happen except one line.
5. **Friend:** touch nothing for two minutes. A computer takes his army. He takes it back with one press.
6. **You:** send him away, two presses. Your match should be gone from his list, and stay away.
7. Open a new match. When he is in, **you** leave. He should play on after a few seconds.

**If it fails,** both send the file `together.txt`. It has no address in full.

- On a Mac: `~/Library/Application Support/Godot/app_userdata/Tidebreak Wars/`
- On Windows: `%APPDATA%\Godot\app_userdata\Tidebreak Wars\`

## Was the door safe?

It was good enough for friends with a code, and not for everybody. I read `src/Together/Far/` as an attacker would. This is what I found, and all of it is repaired:

| What somebody could do | Now |
| --- | --- |
| Say that he leads the match. The others then forgot their friends and let in whom he wanted | Only the one whom the match itself follows is believed |
| Take several armies over one way, with several keys | One way is one person |
| Know you again tomorrow: every host saw the lasting key of your game | A new key for every open match, and nobody there is remembered |
| Use you against somebody else: with a wrong sender, or with an address that he told, the game sent long letters to a third | Short letters until the address has answered, and very few. What a stranger says about addresses is not heard |
| Lure the host away with a false *IS BACK* | There is no such key in an open match |
| Give a new host turns that were never played | A new host takes no turns from others. Whoever differs gets the match anew |
| Stop everybody by saying that his match is another one | The first time he gets the match anew, the second time he has to go. Nobody waits |
| Pause, change the speed, give up for his whole side, write words with the drawing pen | None of it is possible in an open match |
| Use up the line of the host or of the others | All who come in together share 130 KB a second, and what goes through somebody else for a stranger has 40 |
| Hurt the one who joins, with a damaged match | It is refused. If it breaks later, the page comes back |
| As a host, push out the saved wars and evenings of his guests by sending new ones | Nothing of that kind is heard from a stranger |
| Say good-bye to the way below and talk on: he was no stranger any more, and everybody waited for him | Who came as a stranger stays one |
| Ask for the whole match again and again, or change his chair a hundred times a second | Eight times in ten minutes for one address; four changes a second |
| Shut the door with junk letters, or with sixteen addresses | Junk costs nothing, each address has its own limit, and old entries go after a minute |

A second reader with fresh eyes found the last four, and some smaller ones. The crowd below found one more: a new host forgot his guests before they had found him, and the match went on in pieces. Now they stay together.

Saving as a guest without a code crashed the game. That is repaired too.

**What a stranger can still learn:** your internet address, your name and crest, the coast, and that you play now. The phone book keeps an address for about half an hour. Whoever looks for a match stands in it too.

## How it works

- **Names in the phone book.** Each day (UTC) has four names, made from the rules of the game. A host writes himself under one of them, and whoever looks reads all four. Other versions have other names, so they never meet. After seven seconds yesterday and tomorrow are read too.
- **Three small letters.** Most routers only let in who was called. So whoever looks also writes himself down, and the host sends him one short letter: that opens the door. He asks, and the host answers with a card: the host's name, coast, people, computers, free armies, minutes. The card is exactly as long as the question.
- **The phone book is not believed.** A false entry gets two letters and shows nothing. One address counts for four doors at most.
- **The match comes first.** A host answers at most 25 questions a second, and six from one address in ten seconds. He calls at most twelve people a second, and nobody more than twice who never asks.
- **A full match says that it is full.** So whoever presses late is told at once, and it is back in the list when somebody leaves.
- **The card is written by a stranger.** Its name is shortened and cleaned like every name, and drawn as plain text. An unknown coast shows a chart.

| File | What is in it |
| --- | --- |
| `src/Together/Far/OpenLetter.cs`, `OpenSearch.cs`, `FarCarrier.Open.cs` | The three letters, the one who looks, the host |
| `src/Together/Referee.Open.cs`, `Session.Open.cs` | What strangers may do in a match |
| `game/TogetherScreen.Open.cs`, `FriendsPanel.Open.cs`, `Battle.Open.cs` | The list, the question, the keys of the host |
| `src/TogetherTest/Crowds.cs`, `Crowds.Liars.cs` | A crowd in imitated houses, and liars |

## Strangers who spoil a match: what I decided

| He | What happens |
| --- | --- |
| sells everything | Three buildings in two minutes, no more. Everybody else has what he had |
| gives orders by the thousand | 15 a second are done, which is more than any hand gives. With 400 waiting he is out for good |
| attacks his own side | A building of a friend counts three, a unit one, at most four in ten seconds. At ten he is out for good |
| stands still | After two minutes a computer leads. Five minutes later he has to go |
| is too slow or too far | Over half a second away, or 2.5 seconds behind, for eight seconds: a computer leads until it is better. The third time he has to go |
| does not choose an army | After one minute he has to go. Two people at most choose at the same time |
| leaves and comes again | Five times in 20 minutes from one address. He only gets an army of the side that he has seen |
| comes with a friend from the same house | Two from one address at most |
| is sent away | His key and his address are out for this match, also with the next host |

- **Nobody waits for a stranger,** neither while the match begins nor later.
- **Only for friends:** missions, the war for the coast, coasts that somebody has drawn, and tournaments cannot be open.
- **Somebody can still play badly on purpose.** No rule finds that. The host has the cross.

## Measured

All with imitated routers and a phone book of our own, on a clock of their own (`TogetherTest open`).

MEASURED

## Not proven

- **The real phone book.** This machine lets no such letters out. How quickly it names a new match, and how many of the entries it gives are old, only the trial above shows.
- **Real strangers.** The limits for orders, sales and damage to friends come from computers that play, not from people.
- **Hosts behind a router that gives everybody another door** (some phones as a network, some companies) are found by nobody with the same kind of router. As with the code, a third person mends it, but in an open match nobody knows one.
- **A changed program sees everything.** Every computer plays the whole match, so somebody who changes his game can see the whole map, as a guest too, and before he has chosen. It is the same among friends. Only a server that keeps the match for itself could stop it.
- **Many thousands of matches.** A place of the phone book names about 50 addresses at a time. With four names that is enough for some hundred matches. After that each player sees another part of them.
