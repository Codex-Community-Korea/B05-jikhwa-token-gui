using UnityEngine;

public sealed partial class GameClock
{
    int trainingAtFirstHit;
    bool lessonRolled;

    string LessonHint => lesson switch {
        5 => "먼저 Z로 허수아비를 베어 보게. 검을 휘두르는 연습이야.",
        6 => $"수련장 안에서만 Q로 1년을 넘길 때마다 공격력이 {Rules.attackPerYear} 올라. 지금 해 보게.",
        7 => lessonRolled ? "잘 피했군! 마을로 돌아가 보세." :
            $"공격력 {Attack-Rules.attackPerYear} → {Attack}! 다음부턴 여기서 바로 Q를 쓰면 돼. 이제 Space로 굴러 보게.",
        _ => ""
    };

    // Run after combat so only a real dummy hit, training gain and roll count.
    void TickLesson(){
        if(!InYard || Ended) return;
        switch(lesson){
            case 5:
                // A frame can last up to .25s, slightly longer than the hit flash.
                if(cooldown<=0 || flash<-.031 || slashDir.x<.42f) return;
                trainingAtFirstHit=Training;
                lesson=6;
                break;
            case 6:
                if(Training<=trainingAtFirstHit) return;
                facing=Vector2.right;
                lessonRolled=false;
                lesson=7;
                break;
            case 7:
                if(recovery>0) lessonRolled=true;
                if(!lessonRolled || recovery>Rules.rollCooldown-.85) return;
                SwitchHall();
                lesson=8;
                break;
        }
    }
}
