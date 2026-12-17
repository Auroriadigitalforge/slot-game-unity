# Unity Slot Machine

A 2D slot machine game built with Unity `6000.5.1f1` and URP. It includes three animated reels, four weighted symbols, a balance and adjustable bets, win feedback, sound effects, and a WebGL build.

## Game overview

- Spin three reels and win when all three land on the same symbol.
- Choose a bet from 10, 20, 50, or 100 coins. Wins pay the symbol's multiplier times the bet, with a consecutive-win streak bonus.
- Lucky 7 is the jackpot symbol: a match grants a free spin. If your balance is too low to play, the refill prompt lets you start again.
- Use the paytable to review symbol multipliers. Sound effects can be muted in-game.

## Controls

- Select **SPIN** or pull the lever to play; press **Space** as a keyboard alternative.
- Use **− / +** to lower or raise the bet.
- Open the paytable or toggle sound with the corresponding buttons.

## Run from Unity

1. Open this folder in Unity Hub with Editor `6000.5.1f1` (WebGL Build Support is needed to make a new browser build).
2. Open `Assets/Scenes/MainSlotScene.unity` and press Play.
3. To run the tests, open **Window > General > Test Runner**, choose **EditMode**, and run the suite.

## Run the WebGL build

Serve `Build/WebGL` over HTTP; opening `index.html` directly from the filesystem is not supported. From the project root, run:

```powershell
py -m http.server 8000 --directory Build/WebGL
```

Then open `http://localhost:8000` in a browser. The project includes a responsive WebGL template in `Assets/WebGLTemplates/Responsive`.

## Bonus features

- Consecutive wins increase the payout multiplier up to 3×.
- A Lucky 7 jackpot match awards one free spin.
- Win and jackpot popups, a win-streak display, reel-stop and win sounds, and a mute control provide additional feedback.

## Implementation approach

`SymbolData` ScriptableObjects hold each symbol's identity, sprite, payout multiplier, spawn weight, and bonus flag. `SlotEngine` uses weighted `System.Random` selection and contains the win and payout rules independently of the UI. `SlotGameManager` coordinates balance, bets, spins, and bonuses; `ReelController` handles the staggered reel animation; and the UI and audio components present the results.

The project keeps Unity-generated `Library`, `Temp`, and `Logs` files out of version control. The WebGL output is included in `Build/WebGL` for review and browser play.
