public sealed partial class GameClock
{
    int edgeLevel;
    int EdgeBonus => edgeLevel * 2;
    int EdgeCost => 6 * (edgeLevel + 1);
    bool ForgeClosed => ForgeYear >= 0 && SinceForge >= 40;

    string SmithLabel(int station)
    {
        if (station == 1)
            return edgeLevel >= 3 ? "강화 완료 · 공격 +6" : $"검 강화 +2 · 금화 {EdgeCost}";
        if (station == 2) return "대장장이와의 추억";
        if (ForgeClosed) return "대장장이의 편지";
        if (Blade) return "대장장이와 대화";
        if (ForgeYear < 0) return "명검 제작 의뢰 · 20년";
        return SinceForge >= 20 ? $"명검 수령 · {40-SinceForge}년 남음" : $"제작 중 · {20-SinceForge}년 남음";
    }

    void SmithService(int station)
    {
        if (station == 1)
        {
            // Sharpening technique carries over when the master blade replaces the sword.
            if (edgeLevel >= 3) { Notify("최종 강화 단계입니다. 공격력 +6"); return; }
            if (Gold < EdgeCost) { Notify($"금화가 부족합니다. 필요 {EdgeCost}개 / 보유 {Gold}개"); return; }
            Gold -= EdgeCost;
            edgeLevel++;
            Publish();
            Notify($"검 강화 {edgeLevel}/3 · 공격력 +2 (현재 {Attack}) · 명검에도 유지됩니다.");
            return;
        }

        if (station == 2)
        {
            if (ForgeYear < 0) Say("용사　벽에 빼곡한 손자국들. 저마다 검 한 자루를 맡긴 사람들일까?");
            else if (Blade) SceneText("blade");
            else if (SinceForge >= 10) SceneText("handle");
            else SceneText("order");
            return;
        }

        if (ForgeClosed)
        {
            SceneText("letter");
            SceneText(Blade ? "kept" : "missed");
            SceneText("chair");
            if (!Blade) Say("용사　맡긴 검은 이제 없구나.");
        }
        else if (Blade) Say("대장장이　검은 손에 잘 맞나? 자루가 헐거워지면 언제든 가져오게.");
        else if (ForgeYear < 0)
        {
            ForgeYear = Years;
            SceneText("order");
            Say("대장장이　20년 뒤부터 찾을 수 있네. 맡긴 지 40년이 되면 이 대장간도 문을 닫아.");
        }
        else if (SinceForge < 20)
        {
            if (SinceForge >= 10) SceneText("handle");
            Say($"대장장이　아직 담금질 중이네. {20-SinceForge}년 뒤에 다시 오게.");
        }
        else
        {
            Blade = true;
            Publish();
            SceneText("blade");
            Say($"용사　명검을 받았다! 공격력 +{Rules.bladeBonus} · 현재 공격력 {Attack}");
        }
    }
}
