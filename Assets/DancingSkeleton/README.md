# Skeleton Shuffle: Temple of the Golden Crown

## Play
1. Open the project in Unity 6000.3.24f1.
2. Open `Assets/DancingSkeleton/Scenes/MainMenu.unity` and press **Play**.
   (Build order: MainMenu → Temple → Victory. It's already set in Build Profiles.)

If a scene ever gets broken, use **Dancing Skeleton → Rebuild All Scenes** from the menu bar to regenerate all three.

## Controls
| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Camera | Mouse | Right stick |
| Run | Shift | Left trigger |
| Jump | Space | A |
| Interact / talk | E | X |
| Dance-battle steps | Arrow keys (or WASD) | D-pad |
| Move Book | Hold Tab | Y |
| Pause | Esc | Start |

## How the temple works
- **Foyer**: the entrance slams shut behind you. Read the tablet.
- **Great Hall**: Sir Rattleton wakes up, blocks the treasure gate, and teaches you the *Femur Shuffle*.
- **Gallery of Lost Notes** (east): find the musical notes (two of them need a jump). Two minions patrol. If one catches you,
  you have a dance battle. Win and you learn its move (*Rattle Rumba*, *Pelvis Pop*). Lose and you drop a note.
  When you have all 7 notes, the golden music box gives you the **Key of Melody**.
- **Disco Crypt** (west): DJ Skelly's giant dance pad (Simon-says, 3 rounds). Then he teaches the *Skull Spin* and gives you the **Key of Groove**.
- **Grand Dance-Off**: with 2 keys and 4 moves, talk to Sir Rattleton. He calls out the move names and you dance them from memory.
- **Treasure Chamber**: take the Golden Crown. The temple starts collapsing, so run south to the exit before the timer hits zero.

## Assets
- KayKit Character Pack: Adventures 1.0 (Rogue = the explorer)
- KayKit Character Pack: Skeletons 1.0 (Warrior = Sir Rattleton, Mage = DJ Skelly, Minion, Rogue)
- KayKit Dungeon Remastered 1.0 (walls, floors, props)

All KayKit packs are by Kay Lousberg (CC0). Music and sound effects are synthesized in code (`AudioSynth.cs`).
