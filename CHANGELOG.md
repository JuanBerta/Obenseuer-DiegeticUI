# Changelog

## 1.3.1
- "Needs a drink", "Craving smoke", "Itching to bet" and "Mushroom need high" (was "Mushroom itch") now appear only when the craving reaches 90% (flashing from 95%), and their bars turn red at 90%. A craving only does damage at 100%, and satisfying it early feeds the addiction.
- BEST BETS no longer suggests mushrooms to calm the mushroom craving.

## 1.3.0
- Renamed from Diegetic UI to Pocket HUD. The plugin id, the DLL and the config file change (BepInEx/config/com.juanberta.obenseuer.pockethud.cfg), so settings start from the defaults. The values other mods read for the paper look keep their old names, so Bank Inventory, Recipe Marker and Loot Map still work with it.
- New setting General > Look: Plain (default) or Paper. Plain is a cleaner HUD like UI Overhaul's: needs as a list down the right edge, time and money as plain text at the top right, an expectations bar at the top centre, dark notification boxes, equipped items in the bottom corners, and the game's own menus (no paper theme, no folder tabs, and the other mods' paper looks are off). In menus the list adds your expectations and addictions. The best-bets pages and tenant sheets are part of the Paper look only.
- Plain look: expectations and addictions are in the right-hand list during play too, not only in menus. While it shows them, Skills Pack's Expectation HUD stays off, so there is no second bar at the top. New setting Parts > ExpectationBar (off by default) draws a bar at the top centre as well.

## 1.2.0
- Status clipboard: your expectations (Low / Middling / High, with a marker at the neutral 50) and each addiction you have, with how hooked you are and how much you crave it right now. The duck addiction counts too.
- New BEST BETS pages on the clipboard (click the tab at its foot): the best 3 items in your pockets, and the best 3 for sale on the map you are in (vending machines and open markets, with prices), to raise or lower expectations and to calm alcohol, smoking and mushrooms.
- Tenement page: the clipboard becomes tenant sheets. BEST TENANTS (who would pay the most for your apartments), NEXT UPGRADES (the upgrades that bring a better tenant closest) and REPLACE TENANT (occupied apartments where someone would pay more). Click the tab to flip.
- New settings: ExpectationsAndAddictions, BestItemHints, BestTenants (Parts).

## 1.1.3
- Fixed: the game got slower the longer you played, mostly after opening the Bank Inventory. The menu theme only checks what is on screen and no longer piles up ruled edges.

## 1.1.2
- Easier to read: the ink is darker and the light text brighter, in the HUD and the menus.
- Grey text on paper now gets full ink; dark text on a dark panel (like a fermentation's details) turns light with a thin dark edge.

## 1.1.0
- New look from the game itself: HUD pieces are ruled grey forms like the Tenement drawing (speckled paper, ink rules, spaced typewriter capitals), in the game's colours.
- Needs strip as a title block; health and mind in octagon badges; warnings as ruled tickets; wallet as a ledger; notifications, item cards and the menu status sheet as forms.
- Menus use the drawing-sheet grey with ruled edges instead of cardboard and manila; the open tab is the game's amber.
- Fixed: the HUD covered the building-mode furniture bar (L); it hides while the building menu is open.

## 1.0.6
- Fixed: the status clipboard in menus (and the watch and receipt) covered the game's skill level-up popup on the right. They step aside while it shows.

## 1.0.5
- Fixed: lowering Scale moved the HUD toward the middle of the screen. The needs strip, tags and slips now stay at the screen edges at any Scale, and the menu clipboard stays beside the inventory panel.
- The game's look-at text (item name, amount) is lifted above the needs strip instead of hiding behind it.
- Paper menus: vending machine rows are paper with readable names and prices; action buttons (Buy, Sell, Use, Equip...) keep the game's brown buttons with light text; the note title bar matches the Tasks title bars.

## 1.0.4
- Item panel buttons (Buy, Sell, Use, Eat...) keep the game's look with readable text in the paper menus, also in trade screens.
- Paper menu text gets its colour right away: no white flash when a menu, page or storage opens.
- The HUD hides while another mod's window is open (Scam Artist's ledger, Special Orders...).

## 1.0.3
- Paper menus: text colours follow panels the game switches between light and dark (Items page section headers, Tasks title bars), so they no longer fade.
- Paper menus: highlight rows on the Items page lie on paper instead of showing dark cardboard bands.
- The menu clipboard, watch and receipt step aside while an item tooltip would overlap them.

## 1.0.2
- Warning stamps (Police, Fungus, Rad...) are now stamped on paper, so they stay readable on dark scenes and at night.

## 1.0.1
- Fixed the label of item action buttons (Eat, Slaughter, Drink...) turning invisible with the paper menus: text on the game's own buttons keeps its colour.

## 1.0.0
- First release: needs on masking tape, health and mind dials, warning stamps, LCD wristwatch, receipt wallet with payment lines, typed notification slips, equipped-item luggage tags, status clipboard, folder tabs and storage box labels in menus.
- Paper menus: cardboard frames, manila rows and cards with ink text (Tasks, Notes, Character, inventory lists); colours only, fully restorable.
- Bank Inventory and Loot Map panels switch to the paper look when installed (each optional).
- Hidden on loading screens, the pause menu and during conversations; follows the game's own HUD visibility everywhere else.
- No false "+ received" lines when a save loads.
