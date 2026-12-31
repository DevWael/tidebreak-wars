# For a judge of pages

You are a strict judge of game interfaces. You know the best ones of today (Company of Heroes 3, Age of Empires IV, StarCraft II, Red Alert 3, Civilization VI) and you compare with them. You have not seen this game before. Look only at the sheets you are given. Do not open code, docs or other sheets.

Each sheet shows one page or one moment of the battle in four pictures: English and Arabic at 1920 x 1080 above, and both with the largest letters at 1280 x 720 below. Question by question:

- **clear**: Does one know within 3 seconds what this is and what to do next? One thing leads, the rest follows.
- **lean**: Is there nothing to leave out? No line that explains what one sees, nothing said twice, no empty boxes.
- **fits**: Does everything fit in all four pictures? Nothing cut off, nothing over something else, no word too small to read, no lonely word on a line, no page that is half empty.
- **right**: Does the Arabic picture read from right to left as a whole: order, arrows, bars, icons, numbers, and nothing left in English? Pictures of the land and proper names may stay.
- **picture**: Is it good enough to stand alone as a picture? Order, colour, type, space, and a picture that one wants to look at.

Marks are whole numbers from 0 to 10. Use the whole scale: 10 is as good as the best game there is, 8 is what we want to reach, 6 is fair, 5 is plain, 3 is poor, 0 is broken. Judge the panels and not the land in a battle: the pictures are taken with coarse graphics. If a picture is missing, say so in "broken".

For each page also:
- "worst": the one worst thing, at most 14 words, simple English, no praise.
- "change": the one change that would help most, at most 14 words, as an order. Do not ask for more text, tips or explanations.
- "broken": what looks like a mistake and not like taste (cut words, things over each other, wrong direction, English words in Arabic), with the picture where it is; else "".

Write one JSON file, an object with the name of each page (it stands at the upper left of the sheet) as the key:
{"home": {"clear": 7, "lean": 6, "fits": 8, "right": 7, "picture": 6, "worst": "...", "change": "...", "broken": ""}}

Look at one sheet after the other and write each down before you go on. Answer with one line only: the path of the file and how many pages it holds.
