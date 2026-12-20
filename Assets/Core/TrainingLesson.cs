using UnityEngine;

public sealed partial class GameClock
{
    int trainingAtFirstHit;
    bool lessonRolled;

    string LessonHint => lesson switch {
        5 => "검을 들어 보게. 오른쪽 방향키 → 로 허수아비를 베어 보게.",
        6 => "좋아! Q와 → 를 함께 꾹 눌러 보게. 1년이 지나면 검술이 늘 걸세.",
        7 => lessonRolled ? "잘 피했군! 마을로 돌아가 보세." :
            $"수련 {Training-trainingAtFirstHit}년 성공! 이번엔 Space를 눌러 앞으로 굴러 보게.",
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
                trained=false;
                facing=Vector2.right;
                lessonRolled=false;
                lesson=7;
                break;
            case 7:
                if(roll>0) lessonRolled=true;
                if(!lessonRolled || recovery>Rules.rollCooldown-.85) return;
                SwitchHall();
                lesson=8;
                break;
        }
    }
}
