using UnityEngine;

// One place that maps physical keys to actions. WASD with J as the large button and K beside it
// follows the usual keyboard layout of Zombie High School. Arrows, Z and Space still work.
// The web page's touch pad sends the same keys, so touch needs no separate path in the game.
public static class HeroInput {
    static bool Down(KeyCode a,KeyCode b)=>Input.GetKeyDown(a) || Input.GetKeyDown(b);
    static bool Held(KeyCode a,KeyCode b)=>Input.GetKey(a) || Input.GetKey(b);
    static int Axis(bool plus,bool minus)=>(plus?1:0)-(minus?1:0);
    public static Vector2 Move=>GameClock.Direction(
        Axis(Held(KeyCode.RightArrow,KeyCode.D),Held(KeyCode.LeftArrow,KeyCode.A)),
        Axis(Held(KeyCode.UpArrow,KeyCode.W),Held(KeyCode.DownArrow,KeyCode.S)));
    // Held up or down, for lists that repeat.
    public static int HoldY=>Axis(Held(KeyCode.DownArrow,KeyCode.S),Held(KeyCode.UpArrow,KeyCode.W));
    public static int StepX=>Axis(Down(KeyCode.RightArrow,KeyCode.D),Down(KeyCode.LeftArrow,KeyCode.A));
    // Menus count rows downward.
    public static int StepY=>Axis(Down(KeyCode.DownArrow,KeyCode.S),Down(KeyCode.UpArrow,KeyCode.W));
    public static bool Accept=>Down(KeyCode.Z,KeyCode.J) || Input.GetKeyDown(KeyCode.Return);
    public static bool Strike=>Held(KeyCode.Z,KeyCode.J);
    public static bool Back=>Down(KeyCode.X,KeyCode.K);
    // K rolls in the field and steps back in menus, so only X opens the pause menu.
    public static bool Roll=>Down(KeyCode.K,KeyCode.Space);
    public static bool Pause=>Input.GetKeyDown(KeyCode.X);
    public static bool Slow=>Input.GetKey(KeyCode.E);
}
