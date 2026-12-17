
# Unity Slot Machine

A 2D slot machine game built with Unity `6000.5.1f1` and URP. It features three animated reels, four weighted symbols, a balance system, adjustable bets, win streak bonuses, free spins, sound effects, and a responsive WebGL build.

## Play the Game

**[Play Unity Slot Machine](https://auroriadigitalforge.github.io/slot-game-unity/Build/WebGL/)**

Play directly in your browser. For the best experience, use a mobile device in portrait orientation.

## Game Overview

- Spin three reels and win when all three land on the same symbol.
- Choose a bet from **10, 20, 50, or 100** coins. Wins pay the symbol's multiplier times the active bet, with a consecutive-win streak bonus.
- **Lucky 7** is the jackpot symbol: matching all three awards one free spin.
- If your balance drops below the minimum bet, a refill prompt lets you continue playing.
- Open the paytable to review symbol multipliers.
- Sound effects can be muted using the in-game sound control.

## Gameplay Platform

- **Primary Platform:** Mobile browsers.
- **Orientation:** Portrait mode.
- **Secondary Platform:** Desktop browsers (gameplay may require browser zoom or a narrower window).
- **Build:** Unity WebGL.

The game is primarily designed for mobile screens and portrait orientation. Desktop browsers are supported, but the layout is optimized for mobile-sized viewports and may not scale perfectly to wider laptop screens.


## Controls

- Click **SPIN**, pull the lever, or press **Space** to play.
- Use **− / +** to decrease or increase the bet.
- Use the paytable button to review symbol payouts.
- Use the sound button to toggle audio.

## Run from Unity

1. Clone this repository or download and extract the ZIP:

   ```bash
   git clone https://github.com/Auroriadigitalforge/slot-game-unity.git
   ```

2. Open the project folder in **Unity Hub** using Editor `6000.5.1f1`.
   - **WebGL Build Support** is required only if you want to create a new browser build.
3. Open `Assets/Scenes/MainSlotScene.unity`.
4. Press **Play** in the Unity Editor.

### Run Automated Tests

1. Open **Window > General > Test Runner**.
2. Select **EditMode**.
3. Click **Run All**.

The automated tests verify core game logic independently of the UI, including:
- Weighted random symbol selection.
- Payout calculations.
- Win streak multipliers.
- Bonus and free spin rules.

## Run the WebGL Build

The pre-built WebGL player is included in `Build/WebGL` and uses the responsive template located at:

`Assets/WebGLTemplates/Responsive`

Because browsers restrict local file loading for WebGL, you must serve the build over HTTP instead of opening `index.html` directly.

**Windows (PowerShell / CMD):**

Run this command from the project root:

```powershell
py -m http.server 8000 --directory Build/WebGL
```

**macOS / Linux:**

```bash
python3 -m http.server 8000 --directory Build/WebGL
```

Then open the following address in your browser:

**http://localhost:8000**

## How to Verify

- Confirm all three reels animate smoothly and stop in a staggered sequence.
- Verify that matching three symbols triggers the correct payout.
- Change bets (**10, 20, 50, 100**) and confirm payouts scale with the active bet.
- Check that consecutive wins increase the streak multiplier up to **3×**.
- Verify that a **Lucky 7** match triggers a free spin popup and awards a bonus spin.
- Reduce your balance below the minimum bet to verify that the refill prompt appears.
- Toggle audio mute and open the paytable to confirm the UI controls respond correctly.

## Bonus Features

- **Win Streak System:** Consecutive wins increase the payout multiplier up to **3×**.
- **Lucky 7 Jackpot:** Matching three Lucky 7 symbols awards one free spin.
- **Win Feedback:** Win and jackpot popups provide clear feedback.
- **Audio Feedback:** Reel-stop and win sound effects enhance the gameplay experience.
- **Sound Toggle:** Players can mute or unmute in-game audio.
- **Responsive WebGL Build:** A responsive browser build allows the game to be played without opening the Unity Editor.

## Implementation Approach

The project uses a modular architecture to separate game logic, gameplay management, animations, and presentation.

- **`SymbolData` (ScriptableObject):** Stores each symbol's identity, sprite, payout multiplier, spawn weight, and bonus flag.
- **`SlotEngine`:** Uses weighted `System.Random` selection and encapsulates win conditions, payout calculations, and bonus rules independently of the UI.
- **`SlotGameManager`:** Coordinates the player's balance, bets, spins, and bonuses.
- **`ReelController`:** Handles reel spinning and staggered stopping animations.
- **UI Components:** Manage buttons, popups, the paytable, balance, bets, and gameplay feedback.
- **Audio Components:** Handle reel-stop sounds, win effects, and audio mute functionality.

## Repository Notes

- Unity-generated folders such as `Library`, `Temp`, and `Logs` are excluded from version control.
- The pre-built WebGL output is included in `Build/WebGL` for quick review and browser gameplay.
- Automated EditMode tests are included to verify core gameplay logic independently of the UI.
