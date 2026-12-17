# Unity Slot Machine

A 2D slot machine game built with Unity 6000.5.1f1 and URP. It features three animated reels, four weighted symbols, adjustable bets, win streak bonuses, free spins, sound effects, and a responsive WebGL build.

## Game Overview

- Spin three reels and win when all three land on the same symbol.
- Choose a bet from **10, 20, 50, or 100** coins. Wins pay the symbol's multiplier times the bet, with a consecutive-win streak bonus.
- **Lucky 7** is the jackpot symbol: a match awards one free spin.
- If your balance drops below the minimum bet, a refill prompt lets you continue playing.
- Open the paytable to review symbol multipliers. Sound effects can be muted in-game.

## Controls

- Click **SPIN**, pull the lever, or press **Space** to play.
- Use **− / +** to decrease or increase the bet.
- Use the paytable and sound buttons to view payouts or toggle audio.

## How to Run from Unity

1. Clone this repository or download and extract the ZIP:
   ```bash
   git clone [https://github.com/Auroriadigitalforge/slot-game-unity.git](https://github.com/Auroriadigitalforge/slot-game-unity.git)
```

2. Open the project folder in **Unity Hub** using Editor **6000.5.1f1** (*WebGL Build Support* is only required if you want to create a new browser build).
3. Open `Assets/Scenes/MainSlotScene.unity` and press **Play**.
4. To run the automated tests, open **Window > General > Test Runner**, select **EditMode**, and click **Run All**.
* These tests verify core game logic independently of the UI (weighted RNG symbol selection, payout calculations, streak multipliers, and bonus rules).



## How to Run the WebGL Build

The pre-built WebGL player is located in `Build/WebGL` and uses the responsive template in `Assets/WebGLTemplates/Responsive`. Because browsers restrict local file loading for WebGL, serve the folder over HTTP from the project root:

**Windows (PowerShell / CMD):**

```bash
py -m http.server 8000 --directory Build/WebGL
```

**macOS / Linux:**

```bash
python3 -m http.server 8000 --directory Build/WebGL
```

Then open **http://localhost:8000** in your browser.

## How to Verify

* Confirm all three reels animate smoothly, stop in a staggered sequence, and pay out on a 3-of-a-kind match.
* Change bets (**10, 20, 50, 100**) and confirm payouts scale with the active bet.
* Check that consecutive wins increase the streak multiplier (up to **3×**) and a **Lucky 7** match triggers a free spin popup and bonus spin.
* Reduce your balance below the minimum bet to verify the **refill prompt** appears.
* Toggle audio mute and open the paytable to confirm UI controls respond properly.

## Bonus Features

* Consecutive wins increase the payout multiplier up to **3×**.
* A **Lucky 7** jackpot match awards one free spin.
* Win and jackpot popups, a win-streak display, reel-stop and win sound effects, and a mute toggle provide clear feedback.

## Implementation Approach

* **`SymbolData` (ScriptableObject):** Stores each symbol's identity, sprite, payout multiplier, spawn weight, and bonus flag.
* **`SlotEngine`:** Uses weighted `System.Random` selection and encapsulates all win and payout rules independently of the UI.
* **`SlotGameManager`:** Coordinates balance, bets, spins, and bonuses.
* **`ReelController`:** Handles staggered reel spin animations.
* **UI & Audio Components:** Present outcomes, popups, paytable, and sound feedback.

Unity-generated folders (`Library`, `Temp`, and `Logs`) are excluded from version control. The WebGL output is included in `Build/WebGL` for quick browser review.
