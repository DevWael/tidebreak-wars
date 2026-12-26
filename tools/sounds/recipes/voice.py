"""Builds all speech of Tidebreak Wars: twelve crews on the radio, ten of the countries and the announcer Harbour Control.

  voice.py pick <tank|hover|ship|infantry|...|control|file name ...>   makes several takes of each line, transcribes them after processing, keeps the best in voice_takes.json
  voice.py build [names ...]                              rebuilds the .wav files in ../out from voice_takes.json, plus voice_lines.tsv and voice_sources.tsv
  voice.py levels [names ...]                             measures squelch against speech, and how sharp the announcer's s and t are
  voice.py check [names ...]                              transcribes and measures the finished files

Speech: Kokoro-82M (Apache 2.0), run locally. Timbre and delivery come from different blends of its voices, so no crew sounds like a stock voice.
Radio: real walkie-talkie clicks and squelch, a real armoured-vehicle and car cabin response (deconvolved from sweep recordings), real cabin noise.
The crew of the hunter submarine (sub) came later, without those recordings: it borrows click and squelch from finished files of the game, has no cabin response, and its noise is made here.
The sonar lines of the frigate (ship, ability) came later too: they borrow in the same way, with the sound of the ship's own set and a made cabin response.
Folders: SOUND_SOURCES holds dl, index and out (default: the folder above this one), KOKORO the two model files."""
import glob, json, os, re, sys, functools, warnings
os.environ['HF_HUB_OFFLINE'] = '1'; warnings.filterwarnings('ignore')
import numpy as np, scipy.signal as sig, soundfile as sf, pyloudnorm, librosa, numba

HERE = os.path.dirname(os.path.abspath(__file__)); BASE = os.environ.get('SOUND_SOURCES', os.path.dirname(HERE))
OUT, DL, TAKES = BASE + '/out/', BASE + '/dl/', HERE + '/voice_takes.json'
KOKORO = os.environ.get('KOKORO', '/home/ahmad/.local/opt/audio/kokoro').rstrip('/') + '/'
GAME = os.path.join(HERE, '../../../game/sounds/')
R = 44100

# ---------------------------------------------------------------- the lines
LINES = {
 'tank': {
  'select': ["Tank Halberd. Boots dry.", "Engine's warm. Coffee isn't.", "Sixty tons, listening.", "Point me at something.", "Harbour, make it quick."],
  'move': ["Rolling. Mind your toes.", "Tracks turning.", "Slow and heavy. Watch us.", "On our way. Eventually.", "Moving the whole house."],
  'attack': ["Main gun, fire!", "Knock on their door!", "Flatten it!", "Put a hole in it!", "Nothing personal. Fire!"],
  'ability': ["Brakes on. Barrel up.", "Locked down. Reaching far.", "Planted like a lighthouse."],
  'retreat': ["Backing up. Not happy.", "Reverse! Find the reverse!", "Pulling back, guns forward."]},
 'hover': {
  'select': ["Skiff's up! Where to?", "Did somebody say fast?", "Hovering, and bored!", "You called? I'm here!", "Fans hot, hair perfect!"],
  'move': ["Already halfway there!", "Wet or dry, don't care!", "Blink and I'm gone!", "Try and keep up!", "Full fans, no brakes!"],
  'attack': ["Lances are hot!", "You're toast, big guy!", "Hit them and run!", "Poking the big ones!", "Ooh, that one's mine!"],
  'ability': ["Boost! Hold your lunch!", "Everything to the fans!", "Too fast? No such thing!"],
  'retreat': ["Nope! Nope! Leaving!", "Not running! Just relocating!", "Save me a parking spot!"]},
 'ship': {
  'select': ["Lamplighter. Go ahead.", "Kettle's on. Guns, too.", "Listening on all frequencies.", "The sea is patient. Barely.", "Bridge here. Do tell."],
  'move': ["Easing her round.", "New heading. Nice weather.", "As the tide allows.", "Slow bell, steady hands.", "We'll be there by teatime."],
  'attack': ["Open fire, if you please.", "Spoil their whole day.", "One broadside. Politely.", "Guns, introduce yourselves.", "Sink it and log it."],
  'ability': ["One ping. Pardon the noise.", "Knocking on the seabed.", "Anybody home down there?"],
  'retreat': ["Full astern, with dignity.", "Making for deep water.", "We were leaving anyway."]},
 'infantry': {
  'select': ["Riflemen. Boots laced.", "The squad is all here.", "Need somebody on foot?", "We walk. You point.", "Ready when you are."],
  'move': ["Double time!", "Marching. Again.", "On foot, as always.", "Moving up, quietly.", "Keep your socks dry."],
  'attack': ["Light them up!", "Pick your targets!", "Give them the whole magazine!", "Contact! Engage!", "Short bursts, long faces!"],
  'ability': ["Heads down, hold here!", "Quick hands, sharp eyes!", "This ground is ours now."],
  'retreat': ["Fall back! Fall back!", "Live to march again!", "Back to dry land!"]},
 'engineer': {
  'select': ["Toolbox is open.", "Engineers. What broke?", "Measure twice, shoot never.", "Wrench at the ready.", "Nothing we cannot fix."],
  'move': ["Mind the toolbox.", "Carrying the heavy stuff.", "On the way. Slowly.", "Watch the wires.", "Keep the shooting away from us."],
  'attack': ["We will change the locks.", "New owner, coming through!", "On it. Stand back.", "That can be mended.", "Hand me the big wrench."],
  'ability': ["The workshop is open!", "Free repairs, eight seconds!", "Everybody form a line!"],
  'retreat': ["Pack it up! Go, go!", "We are not paid for this!", "Save the tools!"]},
 'pilot': {
  'select': ["Flight lead, listening.", "Nice view from up here.", "Fuel is fine. Go ahead.", "Tower, make it good.", "Wings level, coffee level."],
  'move': ["Turning in now.", "On course, on time.", "Throttle up!", "See you over there.", "Straight over the weather."],
  'attack': ["Locked on!", "Diving in!", "Say goodnight!", "Target is in the glass!", "Special delivery!"],
  'ability': ["Burners on!", "Hold on to something!", "Too fast to catch!"],
  'retreat': ["Heading home.", "I need a pit stop!", "Back to the field!"]},
 'drone': {
  'select': ["Drone online.", "The signal is good.", "I have eyes in the sky.", "Battery, eighty percent.", "Watching everything."],
  'move': ["Gliding over.", "Repositioning.", "Quiet as a moth.", "Following the coast.", "Looking for a better angle."],
  'attack': ["Target is marked.", "Going in.", "Smile for the camera.", "Tracking it now.", "I never miss a party."],
  'ability': ["Scanning the area.", "Nothing hides from this.", "Full power, all sensors."],
  'retreat': ["Losing the signal!", "Coming home.", "Not worth the battery."]},
 'redfoot': {
  'select': ["Comrades, assembled.", "We have tea, and rifles.", "The line is ready.", "Orders from the Union?", "All present. Almost."],
  'move': ["Forward, together!", "The whole line moves.", "We march, and we sing.", "We have walked further.", "One valley at a time."],
  'attack': ["Fire, comrades!", "Send them swimming!", "All together now!", "Show them the door!", "Loud and proud!"],
  'ability': ["Shovels out!", "We live here now.", "Deeper, comrades!"],
  'retreat': ["Back! In good order!", "Regroup at the kettle!", "We will return!"]},
 'redtank': {
  'select': ["Heavy armour, awake.", "The engine is old. The engine is good.", "Steel is listening.", "What shall we flatten?", "Bulwark. It is heavy."],
  'move': ["The ground will shake.", "Forward. Slowly. Forever.", "Nothing is in the way.", "Rolling thunder.", "The road is where we drive."],
  'attack': ["Both barrels!", "Crush it!", "Fire, and again!", "Make a hole!", "Knock, knock."],
  'ability': ["Full ramming speed!", "Hold the tea!", "Brace yourselves!"],
  'retreat': ["Backwards is also a direction.", "We go. For now.", "Save the steel!"]},
 'redboat': {
  'select': ["Silent running.", "Periscope is up.", "Depth is our friend.", "Quiet. Yes?", "The deep is listening."],
  'move': ["Down and forward.", "No bubbles, please.", "Through the dark water.", "Like a cold fish.", "Following the current."],
  'attack': ["Torpedoes away!", "They never look down.", "Flood the tubes!", "Goodbye, little boat.", "A present, from below."],
  'ability': ["Dive! Dive!", "Change of depth.", "Up we go!"],
  'retreat': ["To the deep!", "We were never here.", "Before the tide leaves!"]},
 'redpilot': {
  'select': ["Red wing, ready.", "Cold air, warm engine.", "The sky is also ours.", "Speak, tower.", "Full tank. The aircraft, too."],
  'move': ["Fast and low.", "The wind is with us.", "Climbing.", "Over the top.", "Shortest way is straight."],
  'attack': ["Missiles, go!", "Down comes the hammer!", "Greetings from above!", "I have him!", "Open the doors!"],
  'ability': ["More fire!", "Faster than the news!", "Everything she has!"],
  'retreat': ["Turning home.", "Enough for today!", "To the airfield!"]},
 'control': {
  'capturing': "Enemy engineers are inside our building!", 'captured': "The building is ours. Change the flags.", 'building_lost': "We have lost a building!",
  'air_raid': "Enemy aircraft! Look up, everybody!", 'hacked': "Somebody is inside our computers!", 'submarine': "Something is moving under the water!", 'promoted': "One of our crews has earned a stripe.",
  'flood_soon': "The sea returns in ten seconds! Tanks, to high ground!", 'ebb_soon': "The sea leaves in ten seconds! Ships, to deep water!",
  'flood': "High water. The fleet can sail anywhere.", 'ebb': "Low water. The seabed is open to tanks.",
  'vent_taken': ["Vent secured.", "That vent is ours.", "New vent on the line. Good work."],
  'vent_lost': ["We have lost a vent!", "The enemy has taken our vent!", "Vent gone dark. Take it back!"],
  'attacked': ["Somebody is shooting at us!", "Trouble off your screen, Commander!", "Your crews are taking hits!"],
  'arrived': ["New crews, ready for orders.", "New vehicles have landed."],
  'tank_drowned': ["The sea has taken a tank!", "Tank underwater. That was avoidable."],
  'unit_lost': ["We have lost one of ours.", "One crew down, Commander."],
  'winning': "We are nearly there, Commander. Hold those vents!", 'losing': "The enemy is close to winning! Take their vents, now!",
  'victory': "Victory! The tide is ours!", 'defeat': "Defeat. The sea keeps the rest.",
  'welcome': "Harbour Control, on the air. Mind the tide, Commander.",
  # weapons of mass destruction: no jokes here
  'power_built': "Our strategic weapon stands. The countdown is running.", 'enemy_power': "Warning. The enemy has built a strategic weapon.",
  'power_ready': "Strategic weapon ready. The decision is yours, Commander.", 'enemy_ready': "Warning. The enemy can strike at any moment.",
  'strike_soon': "One minute until the enemy can strike.", 'launched': "Launch confirmed. There is no calling it back.",
  'strike': "Strike incoming! Clear the marked area!"}}

# The special units of the countries, one crew for each. A light touch: proud, dry and good at what they do, and no jokes about a people.
LINES |= {
 'usa': {
  'select': ["Ghost flight. You did not see us.", "Two drones and me, listening.", "Quiet up here. Go ahead.", "Dark side up. What do you need?"],
  'move': ["Slipping through.", "Radar sees nothing. Neither do you.", "Sliding over there."],
  'attack': ["Doors open. Surprise.", "They will hear it afterwards.", "One pass. By the book."],
  'retreat': ["Gone already.", "Fading out. Heading home."]},
 'france': {
  'select': ["Gun truck. Three shells, then we leave.", "The battery is listening.", "Good morning. Coordinates, please.", "One hundred metres is close."],
  'move': ["New address in one minute.", "We never stay for the answer.", "We always leave with style."],
  'attack': ["Three on the way. With compliments.", "Precise, as always.", "All shells away. Do not wait for us."],
  'retreat': ["We were leaving anyway.", "Au revoir, and quickly."]},
 'germany': {
  'select': ["Panther. All systems within tolerance.", "Checked twice. Ready once.", "The gun is long. The list is short.", "Protection is active. So are we."],
  'move': ["Exactly there. Exactly now.", "Forward, on schedule.", "The engine likes this."],
  'attack': ["Target measured. Fire!", "One shot. That is the plan.", "Correct. And gone."],
  'retreat': ["Back, in the right order.", "To the workshop, briefly."]},
 'pakistan': {
  'select': ["Markhor. The sky is closed.", "Radar is turning. Nothing gets by.", "We watch. You sleep.", "The laser is cool. So are we."],
  'move': ["Moving the umbrella.", "The shield goes with you.", "Eight wheels, one horizon."],
  'attack': ["Tracking. Not for long.", "Return it to the sender!", "That was expensive. For them."],
  'retreat': ["Covering the way back.", "The shield is moving home."]},
 'north-korea': {
  'select': ["Sea Tigers. Lights off.", "Quiet as the winter sea.", "We are closer than you think.", "Boat ready. Knives, too."],
  'move': ["In with the tide.", "No wake, no sound.", "Along the shore, slowly fast."],
  'attack': ["Board them!", "Charges set. Mind your ears!", "Now they see us!"],
  'retreat': ["Back into the fog!", "Like we were never there."]},
 'russia': {
  'select': ["Furnace. It is lit.", "Eight rockets. One opinion.", "Short range. Long memory.", "We bring the warm weather."],
  'move': ["Closer. Always closer.", "Patience. We are heavy.", "The road is long. The tubes are longer."],
  'attack': ["All eight! Now!", "Open the furnace!", "Burn the line!"],
  'retreat': ["We go back to reload.", "Enough heat for today."]},
 'china': {
  'select': ["Carrier Hunter. One missile is plenty.", "We need only a place on the map.", "Calm. Loaded. Listening.", "The horizon is within reach."],
  'move': ["Taking a longer view.", "To a better hill.", "Unhurried, and early."],
  'attack': ["It is there already.", "Missile away. Do not blink.", "The big one. Yes."],
  'retreat': ["We were never needed close.", "Back behind the hills."]},
 'egypt': {
  'select': ["Crossing Rig. Water is only a road.", "We have done this before.", "Tell the tanks to bring no towels.", "Old river, new bridge. Go ahead."],
  'move': ["Afloat, and on the way.", "The river taught us.", "Straight across, of course."],
  'attack': ["It stands again in a moment.", "Tools out. Patience.", "We build. Others complain."],
  'retreat': ["Fold the floats! We go!", "Everybody off, then home."]},
 'ukraine': {
  'select': ["Raider here. Already behind them.", "Full tank, two missiles, no map.", "There is straw in everything. It works anyway.", "Did you call? We were passing."],
  'move': ["Look for the dust!", "Shortcut!", "First to arrive, first to leave."],
  'attack': ["Two gifts, and goodbye!", "Hit it from the tall grass!", "Their armour is slow!"],
  'retreat': ["Gone with the wind!", "Catch us tomorrow!"]},
 'iran': {
  'select': ["Drone Truck. The birds are awake.", "Four wings, waiting.", "Small, many, and patient.", "A clear sky is an invitation."],
  'move': ["Moving the nest.", "The birds travel light.", "To a quieter street."],
  'attack': ["Fly, all four!", "Over the wall they go.", "One will find it. Or the next."],
  'retreat': ["Close the nest! We leave!", "Home, before they look up."]}}

# The hunter submarine of NATO. It stands last, because the place of a line in this list decides which click and which noise it gets.
LINES |= {
 'sub': {
  'select': ["Moray. Keep your voice down.", "Headphones on. Go ahead.", "I can hear you smiling.", "Captain speaking. Softly.", "Somebody out there is humming."],
  'move': ["Creeping along.", "Slippers on, everyone.", "Slow ahead. Don't wake the fish.", "A nice, quiet stroll.", "Nobody drop a spoon."],
  'attack': ["Torpedo away. It knows the way.", "Found you. Fire.", "It will follow them home.", "That one is far too noisy.", "Tube one. Thank you."],
  'ability': ["Everything off. Even the fridge.", "Ten seconds of nothing.", "Hush, now. Hands off the torpedoes."],
  'retreat': ["Let's slip away.", "Leaving by the back door.", "Too loud here. Heading home."]}}

def lines():
    for who, acts in LINES.items():
        for act, said in acts.items():
            if who == 'control' and isinstance(said, str): yield f'a_{act}', who, act, said
            else:
                for i, words in enumerate(said): yield (f'a_{act}{i}' if who == 'control' else f'v_{who}_{act}{i}'), who, act, words

# ---------------------------------------------------------------- the characters
# timbre = who it sounds like, manner = how it is spoken, push = how far the manner is exaggerated, shift = pitch and size of the speaker in semitones
WHO = {
 'tank':    dict(lang='en-us', timbre={'bm_lewis': .6, 'am_onyx': .3, 'am_fenrir': .1}, manner={'bm_lewis': .9, 'am_fenrir': .1}, push=1.35, shift=-.8, speed=1.06, lively=8, pitch=85),
 'hover':   dict(lang='en-us', timbre={'af_bella': .7, 'am_puck': .3}, manner={'am_santa': .8, 'af_bella': .2}, push=1.05, shift=-.7, speed=1.1, lively=10, pitch=240, rows=(None, 20)),
 'ship':    dict(lang='en-gb', timbre={'bm_fable': .65, 'bm_george': .35}, manner={'bm_george': .7, 'bm_daniel': .3}, push=.9, shift=-.7, speed=1.02, lively=7, pitch=138),
 'infantry': dict(lang='en-us', timbre={'am_michael': .6, 'am_eric': .4}, manner={'am_michael': .6, 'am_liam': .4}, push=1.2, shift=-.2, speed=1.1, lively=9, pitch=125, tries=(1.0, 1.07)),
 'engineer': dict(lang='en-gb', timbre={'bf_lily': .6, 'af_sarah': .4}, manner={'bf_lily': .7, 'af_kore': .3}, push=1.15, shift=-.9, speed=1.06, lively=8, pitch=200, tries=(1.0, 1.07)),
 'pilot':    dict(lang='en-us', timbre={'af_jessica': .55, 'af_nova': .45}, manner={'af_nova': .6, 'am_puck': .4}, push=1.05, shift=-1.4, speed=1.1, lively=8, pitch=195, tries=(1.0, 1.07)),
 'drone':    dict(lang='en-us', timbre={'am_echo': .6, 'am_liam': .4}, manner={'am_echo': 1.}, push=.8, shift=.5, speed=1.04, lively=5, pitch=130, tries=(1.0, 1.07)),
 'redfoot':  dict(lang='en-gb', timbre={'am_fenrir': .6, 'bm_daniel': .4}, manner={'bm_daniel': .6, 'am_fenrir': .4}, push=1.25, shift=-.5, speed=1.04, lively=8, pitch=115, tries=(1.0, 1.07)),
 'redtank':  dict(lang='en-gb', timbre={'am_onyx': .7, 'bm_george': .3}, manner={'bm_lewis': .6, 'am_onyx': .4}, push=1.2, shift=-1.6, speed=1.0, lively=6, pitch=80, tries=(1.0, 1.07)),
 'redboat':  dict(lang='en-gb', timbre={'bm_daniel': .5, 'am_adam': .5}, manner={'bm_daniel': .5, 'bm_fable': .5}, push=1., shift=-1.1, speed=.98, lively=5, pitch=100, tries=(1.0, 1.07)),
 'redpilot': dict(lang='en-gb', timbre={'bf_alice': .6, 'bf_isabella': .4}, manner={'bf_alice': .6, 'af_bella': .4}, push=1.15, shift=-1.5, speed=1.06, lively=8, pitch=180, tries=(1.0, 1.07)),
 'control': dict(lang='en-gb', timbre={'bf_emma': .6, 'bf_isabella': .4}, manner={'bf_emma': .7, 'bf_isabella': .3}, push=1.1, shift=-.4, speed=1.06, lively=9, pitch=195)}
# Pakistan, North Korea and Ukraine have the crews of the countries that were there before them, with a few new lines.
COUNTRIES = {
 'usa':          dict(lang='en-us', timbre={'af_nova': .6, 'af_heart': .4}, manner={'af_nova': .7, 'am_puck': .3}, push=.95, shift=-1.2, speed=1.04, lively=6, pitch=185),
 'france':       dict(lang='en-gb', timbre={'ff_siwis': .6, 'bf_alice': .4}, manner={'bf_isabella': .6, 'bf_alice': .4}, push=1.05, shift=-.8, speed=1.04, lively=8, pitch=200),
 'germany':      dict(lang='en-gb', timbre={'bm_lewis': .5, 'am_michael': .5}, manner={'bm_daniel': .7, 'bm_lewis': .3}, push=.95, shift=-.6, speed=1.04, lively=5, pitch=105),
 'pakistan': dict(lang='en-gb', timbre={'am_onyx': .5, 'bm_george': .5}, manner={'bm_george': .6, 'am_michael': .4}, push=.95, shift=-.4, speed=1.0, lively=6, pitch=105),
 'north-korea':     dict(lang='en-gb', timbre={'af_kore': .6, 'bf_lily': .4}, manner={'af_kore': .7, 'af_bella': .3}, push=1.05, shift=-.4, speed=1.06, lively=7, pitch=205),
 'russia':       dict(lang='en-gb', timbre={'am_onyx': .6, 'am_fenrir': .4}, manner={'bm_lewis': .5, 'am_onyx': .5}, push=1.1, shift=-1.8, speed=1.0, lively=5, pitch=78),
 'china':        dict(lang='en-us', timbre={'zf_xiaoxiao': .5, 'af_sarah': .5}, manner={'af_sarah': .7, 'af_kore': .3}, push=.95, shift=-.6, speed=1.02, lively=6, pitch=200),
 'egypt':        dict(lang='en-gb', timbre={'bm_george': .5, 'am_adam': .5}, manner={'bm_fable': .6, 'am_michael': .4}, push=1.05, shift=.1, speed=1.03, lively=8, pitch=120),
 'ukraine':        dict(lang='en-us', timbre={'am_liam': .6, 'am_eric': .4}, manner={'am_puck': .6, 'am_liam': .4}, push=1.15, shift=.3, speed=1.1, lively=9, pitch=140),
 'iran':         dict(lang='en-gb', timbre={'bf_isabella': .5, 'af_aoede': .5}, manner={'bf_emma': .6, 'af_aoede': .4}, push=1.0, shift=-.5, speed=1.03, lively=7, pitch=195)}
WHO |= {who: c | dict(tries=(1.0, 1.07)) for who, c in COUNTRIES.items()}
# A calm captain who speaks close to the microphone, half whispering.
WHO |= {'sub': dict(lang='en-gb', timbre={'bf_isabella': .55, 'af_nicole': .45}, manner={'bf_emma': .6, 'af_nicole': .4}, push=.85, shift=-.4, speed=1.04, lively=5, pitch=178, tries=(1.0, 1.07))}
# Orders to shoot are quicker and higher; the emergency lines of the announcer too.
MOOD = {'attack': (1.05, .6), 'retreat': (1.04, .3), 'ability': (1, .1), 'flood_soon': (1.08, .5), 'ebb_soon': (1.08, .5), 'attacked': (1.06, .5), 'losing': (1.06, .4), 'strike': (1.08, .5), 'launched': (.97, -.3), 'enemy_ready': (1.02, .2), 'victory': (.98, .5), 'defeat': (.95, -.5)}

@functools.lru_cache(None)
def kokoro():
    from kokoro_onnx import Kokoro
    return Kokoro(KOKORO + 'kokoro-v1.0.onnx', KOKORO + 'voices-v1.0.bin')

def say(who, act, words, speed, row):
    """row picks which row of the style table is used (None = the one for this text length); rows made for longer texts speak differently."""
    k, w = kokoro(), WHO[who]; style = k.get_voice_style
    every = np.mean([style(v) for v in k.get_voices() if v[0] in 'ab'], 0)
    a = sum(style(v) * p for v, p in w['timbre'].items()); b = sum(style(v) * p for v, p in w['manner'].items())
    s = np.concatenate([a[..., :128], every[..., 128:] + w['push'] * (b[..., 128:] - every[..., 128:])], -1).astype(np.float32)
    if row is not None: s = np.repeat(s[row:row + 1], len(s), 0)
    quick, up = MOOD.get(act, (1, 0)); ratio = 2 ** ((w['shift'] + up) / 12)
    x, r = k.create(words.replace('Markhor', 'Mar-core'), voice=s, speed=w['speed'] * quick * speed / ratio, lang=w['lang'], sentence_pause=.16 if who != 'control' else .24, clause_pause=.06)
    return librosa.resample(x.astype(np.float64), orig_sr=r * ratio, target_sr=R, res_type='soxr_vhq')

# ---------------------------------------------------------------- tools
db = lambda v: 10 ** (v / 20)
def filt(x, kind, hz, order=2): return sig.sosfilt(sig.butter(order, hz, kind, fs=R, output='sos'), x)
def bell(x, hz, gain, q=1.):
    a = 10 ** (gain / 40); w = 2 * np.pi * hz / R; al = np.sin(w) / (2 * q); c = -2 * np.cos(w)
    return sig.lfilter([1 + al * a, c, 1 - al * a], [1 + al / a, c, 1 - al / a], x)
@numba.njit(cache=True)
def follow(level, up, down):
    y = np.empty_like(level); s = level[0]
    for i in range(len(level)): s += (level[i] - s) * (up if level[i] > s else down); y[i] = s
    return y
def squeeze(x, above, ratio, attack=.003, release=.08):
    level = 20 * np.log10(np.maximum(np.abs(x), 1e-5)); env = follow(level, 1 - np.exp(-1 / attack / R), 1 - np.exp(-1 / release / R))
    return x * db(-np.maximum(env - above, 0) * (1 - 1 / ratio))
def drive(x, amount, lean=.12):
    y = sig.resample_poly(x, 4, 1); y = np.tanh(amount * y + lean) - np.tanh(lean); return sig.resample_poly(y / amount, 1, 4)[:len(x)]
def limit(x, top):
    """Looks 2 ms ahead on 4x oversampled peaks, so the ceiling holds between samples too."""
    n = int(.002 * R); peak = np.abs(sig.resample_poly(x, 4, 1)).reshape(-1, 4).max(1)[:len(x)]
    need = np.minimum(1, top / np.maximum(peak, 1e-9))
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    return x * uniform_filter1d(minimum_filter1d(need, 2 * n + 1), n)
def loud(x):
    x = np.concatenate([x, np.zeros(max(0, int(.45 * R) - len(x)))]); return pyloudnorm.Meter(R).integrated_loudness(x)
def weigh(x):
    """The ear's own weighting (the K filter of the loudness standard)."""
    for f in pyloudnorm.Meter(R)._filters.values(): x = f.apply_filter(x)
    return x
def burst(x, seconds):
    """Loudest stretch of this length in dB, as the ear weighs it."""
    n = int(seconds * R); c = np.cumsum(np.concatenate([[0], np.pad(weigh(x), n) ** 2])); return 10 * np.log10((c[n:] - c[:-n]).max() / n + 1e-12)
def spoken(x):
    """Level of the speech itself in dB, as the ear weighs it: 20 ms windows, pauses left out."""
    n = int(.02 * R); w = weigh(x); e = (w[:len(w) // n * n].reshape(-1, n) ** 2).mean(1); return 10 * np.log10(e[e > e.max() * db(-20) ** 2].mean() + 1e-12)
def tame(x, above):
    """Holds single spikes to this many dB above the speech, so one hard consonant cannot decide the level of the whole line."""
    for _ in range(3): x = limit(x, db(spoken(x) + above))
    return x
def trim(x, floor=-36):
    e = np.sqrt(sig.fftconvolve(x ** 2, np.ones(220) / 220, 'same').clip(0)); on = np.flatnonzero(e > e.max() * db(floor))
    a, b = max(0, on[0] - int(.006 * R)), min(len(x), on[-1] + int(.03 * R)); x = x[a:b].copy()
    n = int(.004 * R); x[:n] *= np.linspace(0, 1, n); n = int(.025 * R); x[-n:] *= np.linspace(1, 0, n) ** 2
    return x

USED = {}
@functools.lru_cache(None)
def rec(number, start, length):
    if isinstance(number, str):  # a finished file of the game; a start below zero counts from its end
        x, r = sf.read(GAME + number + '.ogg'); assert r == R; a = round(start * R) % len(x); return x[a:a + int(length * R)]
    f = glob.glob(f'{DL}{number}_*.flac')[0]; i = sf.info(f)
    x, r = sf.read(f, start=int(start * i.samplerate), frames=int(length * i.samplerate), always_2d=True)
    return librosa.resample(x.mean(1), orig_sr=r, target_sr=R, res_type='soxr_hq')
@functools.lru_cache(None)
def cabin(number):
    """Turns a recorded sweep into the response of the cabin. The sweep speeds were measured from the recordings."""
    if number == 'made':  # without the recording: the sound itself, then short made reflections that die away within a tenth of a second
        n = int(.16 * R); h = filt(np.random.default_rng(5).standard_normal(n), 'band', [250, 4000], 1) * np.exp(-np.arange(n) / (.03 * R)); h *= .6 / np.sqrt((h ** 2).sum()); h[0] += .8; return h
    k, b = {6966: (.81972, -.883), 6967: (.81478, -.4642)}[number]
    x = rec(number, 5.5, 7.7); t = np.arange(len(x)) / R + 5.5; f = np.exp(k * t + b); n = 2 * len(x)
    X = np.fft.rfft(x * sig.windows.tukey(len(x), .02), n); S = np.fft.rfft(np.sin(2 * np.pi * f / k) * ((f > 60) & (f < 18000)), n); hz = np.fft.rfftfreq(n, 1 / R)
    h = np.roll(np.fft.irfft(X * np.conj(S) / (np.abs(S) ** 2 + 1e-3 * np.abs(S).max() ** 2) * ((hz > 150) & (hz < 15000)), n), R // 2)
    p = np.abs(h[:R]).argmax(); h = h[p - 60:p + int(.16 * R)]; h[:50] *= np.linspace(0, 1, 50); h *= np.concatenate([np.ones(400), np.exp(-np.arange(len(h) - 400) / (.05 * R))])
    return h / np.sqrt((h ** 2).sum())
def hush(number, length):
    """Made noise for a crew without a recording of its cabin: a soft rush of air, darker towards the top."""
    return filt(np.random.default_rng(number).standard_normal(length), 'low', 700, 1)
def cut(number, start, length, fade_in=.0008, fade_out=.012):
    """A click or a burst of squelch, levelled to its own peak."""
    x = rec(number, start, length).copy(); x -= x.mean(); a, b = int(fade_in * R), int(fade_out * R)
    x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.linspace(1, 0, b) ** 1.5
    return x / np.abs(x).max()

# key_db and end_db: loudest 10 ms of the click or squelch against the loudest 20 ms of speech. noise_db: cabin noise against the speech level. Both as the ear weighs them.
RADIO = {  # three keys (press) and three squelch ends (release) for each crew, from real sets
 'tank':  dict(key=[(1130, 8.356, .055), (1130, .055, .04), (7413, .518, .05)], end=[(1130, 4.068, .105), (1130, 4.268, .10), (1130, 4.395, .11)], key_db=-10, end_db=-12,
               low=230, high=4300, amount=2.6, room=6966, wet=-15, noise=(3787, 45., 60), noise_db=-34, tone=[(380, 2.5, .8), (1900, 2.5, .9)]),
 'hover': dict(key=[(1128, 11.285, .03), (1128, .135, .03), (4361, 0, .04)], end=[(1128, 1.632, .125), (1128, 9.80, .15), (1128, 14.84, .13)], key_db=-13, end_db=-12,
               low=320, high=5200, amount=2.0, room=6967, wet=-19, noise=(4247, 4., 20), noise_db=-36, tone=[(300, -2, .7), (3000, 3., .8)]),
 'ship':  dict(key=[(668, .055, .06), (7413, .02, .06), (7413, .85, .06)], end=[(496, 4., .16), (496, 12., .14), (497, 9., .16)], key_db=-14, end_db=-14,
               low=250, high=4600, amount=1.7, room=6966, wet=-21, noise=(3887, 60., 40), noise_db=-35, tone=[(700, 2., .8), (2400, 2.5, .9)])}
# The later crews have the same sets, some better and some worse.
RADIO |= {'infantry': dict(RADIO['hover'], low=300, high=4400, amount=2.4), 'engineer': dict(RADIO['ship'], low=240, high=5000), 'pilot': dict(RADIO['hover'], low=380, high=4200, amount=2.6, wet=-24, tone=[(500, 2, .8), (2600, 3., .8)]),
          'drone': dict(RADIO['hover'], low=260, high=5600, amount=1.5, wet=-26), 'redfoot': dict(RADIO['tank'], low=280, high=3900, amount=2.8), 'redtank': dict(RADIO['tank'], low=190, high=3900, amount=2.8),
          'redboat': dict(RADIO['ship'], low=220, high=3700, wet=-15), 'redpilot': dict(RADIO['hover'], low=360, high=3900, amount=2.9, wet=-24)}

RADIO |= {'usa': dict(RADIO['pilot'], amount=1.7, wet=-26), 'france': dict(RADIO['engineer'], amount=2.0), 'germany': dict(RADIO['tank'], amount=1.9, high=4900), 'pakistan': dict(RADIO['drone'], amount=1.6, high=5000),
          'north-korea': dict(RADIO['hover'], amount=1.7), 'russia': dict(RADIO['redtank'], amount=2.6), 'china': dict(RADIO['drone'], high=5200), 'egypt': dict(RADIO['engineer'], low=230), 'ukraine': dict(RADIO['hover'], amount=2.5, high=4400), 'iran': dict(RADIO['drone'], amount=1.7)}

# Click: the first 30 ms of a line of the ship, before anybody speaks. Squelch: its last part, after the key is let go (as long as in RADIO['ship'], plus the 32 samples that radio() adds).
RADIO |= {'sub': dict(key=[('v_ship_select0', 0, .03), ('v_ship_select1', 0, .03), ('v_ship_select2', 0, .03)], end=[('v_ship_select0', -.1607, .16), ('v_ship_select1', -.1607, .16), ('v_ship_select2', -.1407, .14)], key_db=-15, end_db=-16,
                      low=200, high=5200, amount=1.35, room=None, wet=None, noise=None, noise_db=-36, tone=[(320, 2., .8), (2800, 2., .9)])}
# The sonar lines of the ship: its own set, with click and squelch from the ship's finished lines like the crew above.
RADIO |= {'ship ability': dict(RADIO['ship'], key=RADIO['sub']['key'], end=RADIO['sub']['end'], room='made', noise=None)}
def heard_on(who, act): return RADIO.get(f'{who} {act}', RADIO.get(who))

def radio(who, x, number, act):
    c = heard_on(who, act); x = trim(x); x = x / np.abs(x).max()
    x = filt(filt(x, 'high', c['low'], 4), 'low', c['high'], 4)
    x = tame(x, 9); x = squeeze(x / np.abs(x).max(), -18, 3.5, .002, .07); x /= np.abs(x).max()
    for hz, gain, q in c['tone']: x = bell(x, hz, gain, q)
    strained = act in ('attack', 'retreat')  # a raised voice has more edge, and pushes the set harder
    if strained: x = bell(x, 2500, 2.5, .7)
    x = drive(x / np.abs(x).max(), c['amount'] * (1.25 if strained else 1)); x = filt(x, 'low', c['high'] * 1.05, 3)
    dry = np.pad(x, (0, int(.05 * R))); room = sig.fftconvolve(x, cabin(c['room']))[:len(dry)] * db(c['wet']) if c['room'] else 0
    x = filt(dry + room, 'high', c['low'] * .8, 2); x = tame(x, 9); speech, top = spoken(x), burst(x, .02)
    key = filt(cut(*c['key'][number % 3]), 'high', 200); key *= db(top + c['key_db'] - burst(key, .01)); end = filt(cut(*c['end'][(number + number // 3) % 3], .003, .05 if who == 'ship' else .012), 'high', 250)
    end = filt(end, 'low', 3000 if who == 'ship' else 5500, 2); end *= db(top + c['end_db'] - burst(end, .01))
    at = int(.03 * R); stop = at + len(x) + int((.045 if who == 'ship' else .01) * R); y = np.zeros(stop + len(end) + 32)
    y[:len(key)] += key; y[at:at + len(x)] += x
    # Cabin noise rides behind the voice while the key is down, ducked like a real set with automatic gain.
    bed = rec(*c['noise']) if c['noise'] else hush(number, 10 * R); i = (number * 7919 * 13) % (len(bed) - len(y) - 1); bed = filt(filt(bed[i:i + stop].copy(), 'high', 280, 2), 'low', c['high'], 2)
    bed *= db(speech + c['noise_db'] - 10 * np.log10((weigh(bed) ** 2).mean())); n = int(.02 * R); bed[:n] *= np.linspace(0, 1, n); y[:stop] += bed
    y[stop:stop + len(end)] += end; return y

def control(who, x, number, act):
    x = trim(x, -42); x /= np.abs(x).max(); x = filt(x, 'high', 85, 2)
    x = bell(bell(bell(x, 190, 1.5, .8), 420, -1.5, 1.), 3600, 2., .8)
    x = tame(x, 10); x = squeeze(x / np.abs(x).max(), -20, 2.8, .004, .1); x = drive(x / np.abs(x).max(), 1.15, .05); x = soften(x)
    h = rec(2640, 0, .35).copy(); h[:int(.006 * R)] *= .3; h = filt(filt(h, 'high', 300, 2), 'low', 6500, 2); h /= np.sqrt((h ** 2).sum())
    y = np.pad(x, (0, int(.22 * R))); y += sig.fftconvolve(x, h)[:len(y)] * db(-17)
    bed = rec(1294, 20., 30); i = (number * 104729) % (len(bed) - len(y)); bed = filt(bed[i:i + len(y)], 'high', 150, 2); y += bed / np.sqrt((bed ** 2).mean()) * db(-62)
    n = int(.18 * R); y[-n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2; return y

def split(x):
    """The voice below and above 5 kHz without any delay between the two."""
    top = sig.sosfiltfilt(sig.butter(3, 5000, 'high', fs=R, output='sos'), x); return x - top, top
def edge(x, seconds=.02):
    """How far the sharpest s or t sticks out: loudest 20 ms at 5 to 11 kHz against loud speech (95th percentile) at 300 Hz to 3 kHz, in dB."""
    n = int(seconds * R); f = lambda lo, hi: np.convolve(sig.sosfiltfilt(sig.butter(4, [lo, hi], 'band', fs=R, output='sos'), x) ** 2, np.ones(n) / n, 'valid'); return 10 * np.log10(f(5000, 11000).max() / np.percentile(f(300, 3000), 95))
def soften(x, over=0., most=8.):
    """Turns the band above 5 kHz down where it rises over the voice around it, by at most 8 dB. It compares with the voice, not with a fixed level."""
    body, top = split(x); n = int(.004 * R)
    smooth = lambda v, k: sig.fftconvolve(v ** 2, sig.windows.hann(k) / sig.windows.hann(k).sum(), 'same').clip(0)
    # An s has no body of its own, so it is held against the loud speech within a fifth of a second, never against silence.
    voice = np.maximum(smooth(sig.sosfiltfilt(sig.butter(2, [300, 3000], 'band', fs=R, output='sos'), x), int(.4 * R)) * 2, 1e-7)
    gap = 10 * np.log10(smooth(top, n) / voice + 1e-9); cut = np.clip(gap - over, 0, most)
    cut = follow(np.append(cut[22:], np.zeros(22)), 1 - np.exp(-1 / .0005 / R), 1 - np.exp(-1 / .04 / R)); return body + top * db(-cut)

def finish(who, x, number, act=''):
    y = (control if who == 'control' else radio)(who, x, number, act); y = filt(y, 'high', 60, 2)
    for _ in range(4): y = limit(y * db(-16 - loud(y)), db(-1.7))
    n = 20; y[:n] *= np.linspace(0, 1, n); n = 300; y[-n:] *= np.linspace(1, 0, n); return y
def write(name, y):
    rng = np.random.default_rng(sum(map(ord, name))); q = np.round(y * 32767 + rng.random(len(y)) - rng.random(len(y)))
    sf.write(OUT + name + '.wav', q.clip(-32767, 32767).astype(np.int16), R, subtype='PCM_16')

# ---------------------------------------------------------------- judging
@functools.lru_cache(None)
def whisper():
    from faster_whisper import WhisperModel
    return WhisperModel('small.en', device='cpu', compute_type='int8', cpu_threads=1)
SAME = {'flair': 'flare', 'sync': 'sink', 'breaks': 'brakes', 'board': 'bored', 'harbor': 'harbour', '60': 'sixty', '10': 'ten', "i'm": 'im', 'whereto': 'where to', 'halbert': 'halberd', 'markor': 'markhor', 'marcor': 'markhor', 'marcore': 'markhor', 'marco': 'markhor', 'teatime': 'tea time', '1': 'one', 'okay': 'ok', 'colour': 'color', 'sea bed': 'seabed', 'skiffs': 'skiff is', "skiff's": 'skiff is', "where to": 'where to'}
def plain(t):
    t = re.sub(r"[^a-z0-9' ]", ' ', t.lower().replace('-', ' ')); t = ' '.join(SAME.get(w, w) for w in t.split()); return t.replace("'", '').replace('sea bed', 'seabed').replace(' ', '')
def hear(y):
    seg, _ = whisper().transcribe(librosa.resample(y, orig_sr=R, target_sr=16000).astype(np.float32), beam_size=5, language='en', condition_on_previous_text=False)
    seg = list(seg); return ' '.join(s.text.strip() for s in seg), float(np.mean([s.avg_logprob for s in seg])) if seg else -9
def melody(x):
    """Middle pitch in Hz and how much the pitch moves, in semitones (a flat reading is under 2, lively speech 3 to 6)."""
    y = librosa.resample(x, orig_sr=R, target_sr=16000); f, _, p = librosa.pyin(y, fmin=55, fmax=500, sr=16000, frame_length=1536); f = f[(p > .03) & ~np.isnan(f)]
    if len(f) < 5: return 0, 0
    s = 12 * np.log2(f / np.median(f)); return float(np.median(f)), float(np.percentile(s, 92) - np.percentile(s, 8))

def takes(): return json.load(open(TAKES)) if os.path.exists(TAKES) else {}
def chosen(names):
    for i, (n, who, act, words) in enumerate(lines()):
        if not names or n in names or who in names: yield i, n, who, act, words

if __name__ == '__main__':
    job, names = sys.argv[1], sys.argv[2:]
    if job == 'pick':
        for i, n, who, act, words in chosen(names):
            t = takes()
            if t.get(n, {}).get('words') == words and '--again' not in names: continue
            tried = []; w = WHO[who]
            for row in (None, 60) if 'tries' in w else w.get('rows', (None, 45, 110, 200)):  # tries: only a few takes, for the many later crews
                for speed in w['tries'] if 'tries' in w else (.95, 1.06) if 'rows' not in w else (.92, .98, 1.04, 1.1):
                    x = say(who, act, words, speed, row); hz, move = melody(trim(x)); tried.append((-abs(move - w['lively']) * .6 - (abs(12 * np.log2(hz / w['pitch'])) if hz else 3) - abs(len(trim(x)) / R - .3 - .3 * len(words.split())) * .5, speed, row, x, hz, move))
            tried.sort(key=lambda q: -q[0]); best = None
            for score, speed, row, x, hz, move in tried[:3 if 'tries' in w else 5]:
                got, sure = hear(finish(who, x, i, act)); right = plain(got) == plain(words); s = score * .35 + sure * 6 + (100 if right else 0)
                if best is None or s > best[0]: best = (s, dict(words=words, speed=speed, row=row, heard=got, right=right, sure=round(sure, 2), hz=round(hz), move=round(move, 1)))
                if right and sure > (-.7 if 'tries' in w else -.45): break
            t = takes(); t[n] = best[1]; json.dump(t, open(TAKES, 'w'), indent=1); print(n, best[1], flush=True)
    elif job == 'build':
        t = takes()
        for i, n, who, act, words in chosen(names): write(n, finish(who, say(who, act, words, t[n]['speed'], t[n]['row']), i, act))
        with open(HERE + '/voice_lines.tsv', 'w') as f:
            f.write('file\tspeaker\twords\n'); [f.write(f"{n}.wav\t{dict(tank='Halberd', hover='Skiff', ship='Lamplighter', sub='Moray', control='Harbour Control').get(who, who.title())}\t{words}\n") for n, who, _, words in lines()]
        # Without the index of the recordings the crews that use them keep the rows they have.
        path = BASE + '/index/orig.tsv'; index = [l.rstrip('\n').split('\t') for l in open(path)] if os.path.exists(path) else None; had = {}
        for row in open(HERE + '/voice_sources.tsv').readlines()[1:]: had.setdefault(row.split('\t')[0], []).append(row)
        with open(HERE + '/voice_sources.tsv', 'w') as f:
            f.write('sound\tsource year\tsource path\tlicence\n')
            for i, n, who, act, _ in chosen([]):
                c = heard_on(who, act); key, end = (c[k][j % 3][0] for k, j in (('key', i), ('end', i + i // 3))) if c else (2640, 1294)
                if index is None and not isinstance(key, str): f.writelines(had.get(n, [])); continue
                f.write(f'{n}\t2025\tKokoro-82M v1.0 text to speech (hexgrad), run locally\tApache 2.0\n')
                if isinstance(key, str):  # borrowed: the second row of a finished line is its click, the third its squelch
                    for what, file, row in ('click', key, 1), ('squelch', end, 2): _, year, source, licence = had[file][row].rstrip('\n').split('\t'); f.write(f'{n}\t{year}\t{source} ({what} taken from the finished {file}.ogg)\t{licence}\n')
                    continue
                for d in dict.fromkeys([key, end] + ([c['room'], c['noise'][0]] if c else [])): f.write(f'{n}\t{index[d][0]}\t{index[d][1]}\tSonniss GDC bundle, royalty free\n')
    elif job == 'levels':  # squelch against speech for the crews, sharpness of s and t for the announcer
        for i, n, who, act, words in chosen(names):
            y, _ = sf.read(OUT + n + '.wav'); c = heard_on(who, act)
            if c is None: print(f'{n:18} L{loud(y):6.1f} s and t {edge(y):+5.1f} dB'); continue
            tail = int(c['end'][(i + i // 3) % 3][2] * R) + 40; talk, end = y[int(.03 * R):-tail - int(.005 * R)], y[-tail:]
            print(f'{n:18} L{loud(y):6.1f} squelch {burst(end, .01) - burst(talk, .02):+6.1f} dB against the loudest speech, {burst(end, .01) - spoken(talk):+6.1f} against its level, peak {20 * np.log10(np.abs(end).max()):6.1f} dBFS')
    elif job == 'check':
        for i, n, who, act, words in chosen(names):
            y, r = sf.read(OUT + n + '.wav'); got, sure = hear(y); ok = plain(got) == plain(words)
            print(f"{'ok ' if ok else 'BAD'} {n:20} {len(y) / r:4.2f}s L{loud(y):6.1f} pk{20 * np.log10(np.abs(y).max()):5.1f} sure{sure:5.2f} | {words} | {got}", flush=True)
