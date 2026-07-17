# Snake – refaktoring legacy kódu

Refaktorovaná verzia jednoduchej konzolovej hry Snake, pôvodne
uverejnenej na Code Review Stack Exchange:
https://codereview.stackexchange.com/questions/127515/first-c-program-snake-game


## Pôvodný problém

Pôvodný kód mal jednu `Main` metódu na ~150 riadkov, ktorá zároveň
počítala herné pravidlá, kreslila do konzoly, čítala klávesnicu
a rozhodovala o konci hry - všetko pomiešané dokopy.

## Kľúčové rozhodnutia

**Oddelenie logiky od GUI.** `GameEngine` vystavuje len stav (`Board`,
`Snake`, `Berry`, `Score`, `IsGameOver`) a dve akcie (`ChangeDirection`,
`Tick`). `ConsoleRenderer` a `ConsoleInputProvider` tento stav iba čítajú
resp. doň posielajú vstup cez rozhrania `IRenderer` / `IInputProvider`.
Vďaka tomu sa dá `GameEngine` otestovať bez konzoly a GUI by sa dalo
vymeniť (napr. za WPF) bez zásahu do herných pravidiel.

**Malé triedy s jednou zodpovednosťou.** Namiesto jedného `pixel` a dvoch
paralelných `List<int>` (x a y súradnice hada) existuje `SnakeBody`,
ktorá si sama stráži svoj zoznam segmentov a vie len rásť/skracovať sa.
`Board` vie len, aké sú rozmery a čo je stena. `GameEngine` tieto kúsky
skladá dokopy a rozhoduje o pravidlách (kolízia, zjedenie bobule, skóre).

**Zmysluplné názvy.** `hoofd` → `Snake.Head`, `xposlijf`/`yposlijf` →
`SnakeBody.Segments` (jeden zoznam `Position`, nie dva paralelné zoznamy
súradníc), `schermkleur` je preč – farba je vecou vykresľovania, nie
stavu hada.

**Injektovaná náhoda.** `IRandomProvider` nahrádza priame volanie
`new Random()` v strede logiky – v teste sa dá dodať predvídateľná
"náhoda" a overiť presné správanie `GameEngine`.