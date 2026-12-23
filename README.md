# Card Wars
(NEWER ANDROID DEVICES - Just tap through the error saying the game is outdated, everything functions.)

Changes in 1.13.0:
- Fixed the black screen on Fionna & Cake level 24, and an enemy turn that could stop halfway
- Coins are the only currency. Gems in an old save become 1,000 coins each
- Hearts are gone: play as much as you like, with no timers and no waiting
- No shop, ads, tracking or in-app purchases, and the app no longer asks for the billing or advertising permissions
- Most tutorials are gone. Two short hints explain the first battle
- Every dungeon is open every day
- Holiday and event heroes can be found in the Algebraic chest
- Tells you when a new version is out and installs it from inside the game
- Starts faster: the three company logos are gone, and loading pictures fill wide phone screens
- Plays offline. It only goes online to look for a new version on GitHub, and sends no player data. Multiplayer and other online buttons are hidden unless `server_url` is set in `server_settings.json`

Earlier changes:
- Updated the project to work with Unity 2022.3.33f
- Fixed multiple shader errors and network errors
- Fixed deprecated code with updated Unity methods

Issues:
There's no ETA on when I'll be able to thoroughly look through the game as I'm currently trying to fix the PvP and Unity Project for Card Wars Kingdom.

A port of the "Adventure Time: Card Wars" mobile game to PC and updated for ANDROID

Floop the Pig! It's Adventure Time CARD WARS! Play the game inspired by the Adventure TIme episode, 'Card Wars'! Summon creatures and cast spells to battle your way to victory.


CARD COMBAT!

Command an army of awesome warriors, including Husker Knights, Cool Dog the Immortal Maize Walker, and even the Pig to destroy your opponent's forces! Place towers and cast spells to unleash ultimo attacks

CUSTOM DECKS!

Collect new cards to customize your deck for each opponent. Level up your creatures, spells, and towers, or fuse them together to make your cards even more powerful.

HIGH STAKES BATTLES!

Think you've got what it takes to be crowned a Cool Guy, or will you end up drinking from the Dweeb cup? Play as Finn Jake, BMO, Princess Bubblegum, Marceline, Flame Princess and more as you wind your way through the Land of Ooo!

It's CARD WARS! 

## Download

* [Latest Windows Version](https://github.com/ThugRod/CardWarsOriginal/releases/download/latest/CardWars-Windows.zip)
* [Latest Android Version](https://github.com/ThugRod/CardWarsOriginal/releases/download/latest/CardWars.apk)
* Linux - Hopefully Coming Soon

## Moving your progress from an older Android version

The key that signed v1.12.9 and earlier was lost, so 1.13.0 installs as a separate app called "Card Wars Original", next to the old "Card Wars". **Don't uninstall the old app until you have seen your progress in the new one.**

* **Android 10 and older:** start the new app and allow it to read storage when it asks. It brings your progress over by itself, on its first start only.
* **Android 11 and newer:** copy one file with a computer:
  1. Start the new app once, then close it completely (swipe it away from the recent apps).
  2. Connect the phone to a computer by USB and choose "File transfer" on the phone.
  3. Copy `Android/data/com.ThugBoatLTD.CardWars/files/game.json` to the computer. Keep this copy as a backup.
  4. Paste it into `Android/data/com.ThugBoatLTD.CardWarsOriginal/files`, replacing the file there.
  5. Start the new app and check your cards and quests. Old gems turn into coins, 1,000 each.

## Images
![CardWars_r8d9H393Tp](https://i.imgur.com/cXUolY0.jpg)
![CardWars_F7nDRbIxel](https://i.imgur.com/N3BH326.jpg)

## Contributing
Card Wars used Unity 2017.4.40f1. Other dependencies may be required.
Imported to Unity 2022.3.33f for Android APK export compatibility
