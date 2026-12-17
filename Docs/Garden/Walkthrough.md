# The Garden After Dusk — solution and QA

**Spoilers for Level 02.**

The three chains represent the three columns of the diamond inlay beside each flower. Gold means that lamp must illuminate the flower. A dark diamond means the lamp must point elsewhere. Combining the actual red, green and blue light also reproduces the petal colours. Drag the lantern bodies vertically. Aim the beam, just below the centre of each lantern, across the centre of a blossom. Each correct mixture must remain uninterrupted for 0.55 seconds. Once a blossom opens it stays open.

From Reset, one possible route is as follows.

1. Bring left and right lamps to the highest flower. Leave the middle one below it. The magenta bloom opens.
2. Keep the left lamp up. Bring the other two to the second flower. The cyan bloom opens.
3. Move left and middle lamps to the third flower. The yellow bloom opens.
4. Bring all three lamps to the lowest flower. White light opens it.

Order is free. A stray third beam spoils a two-lamp mix. The receiver accepts a vertical offset of 33 canvas units on either side of the centre. Releasing is safe. Progress in each flower persists when lights move, until Reset. When all four have opened, the four pool medallions display the answer.

Read left to right. Enter **eye, flower, crescent, diamond** (bank positions **6, 4, 5, 2**), then press Submit. Clear removes the entry without touching the lights. Successful submission returns to MainMenu. Replaying a level does not erase completion.

[First interaction](02-light.png) · [First bloom](03-opening.png) · [Reveal](04-revelation.png) · [Completed](05-complete.png)
