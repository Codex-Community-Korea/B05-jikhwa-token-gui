public sealed partial class GameClock
{
    // 0 available, 1 accepted, 2 delivered. Cleared forests also count on older saves.
    int gelQuest;
    bool collectedGel;
    bool GelReady => collectedGel || Arena.Count(2) == 0;

    string MedicLabel(int station)
    {
        if (station == 0) return $"회복약 구매 · {Price}금화 (보유 {Potions}병)";
        if (station == 1) return Crystal && !Reward ? "약사 · 수정 동굴 보상" : "약사와 대화";
        if (gelQuest == 0) return "재료 의뢰 · 이끼 점액";
        if (gelQuest == 2) return "이끼 점액 · 납품 완료";
        return GelReady ? "이끼 점액 납품" : $"이끼 숲 · 슬라임 {Arena.Count(2)}마리 남음";
    }

    void MedicService(int station)
    {
        if (station == 0)
        {
            if (Gold < Price)
            {
                Say($"약사　한 병에 금화 {Price}개예요. 지금은 {Price-Gold}개가 모자라네요.");
                return;
            }
            Gold -= Price;
            Potions++;
            Notify($"회복약 +1    /    보유 {Potions}병    /    남은 금화 {Gold}개");
            return;
        }
        if (station == 1)
        {
            if (Reward) Say("약사　동굴에 다시 약초를 캐러 갈 수 있게 됐어요. 용사님 덕분이에요.");
            else if (!Crystal)
            {
                OnceText("shop");
                Say("약사　이끼 숲 북쪽 수정 동굴의 수호자를 쓰러뜨리면 금화 12개와 회복약 두 병을 드릴게요.");
            }
            else
            {
                Reward = true;
                Gold += 12;
                Potions += 2;
                Say("약사　수정 동굴을 구해 주셨군요! 여기 약속한 금화 12개와 회복약 두 병이에요.");
            }
            return;
        }
        if (gelQuest == 0)
        {
            gelQuest = 1;
            Say("약사　상처에 붙이는 연고를 만들려면 이끼 점액 한 병이 필요해요. 보답으로 회복약 두 병을 드릴게요.");
            Say(GelReady ? "약사　이미 점액을 모아 오셨군요! 이곳에 한 번 더 말을 걸어 건네주세요."
                         : "약사　이끼 숲의 슬라임을 모두 처치하면 한 병이 모여요. 여기로 가져다주세요.");
        }
        else if (gelQuest == 2) Say("약사　그때 주신 점액으로 만든 연고예요. 마을 아이들 무릎에 딱이죠.");
        else if (!GelReady) Say($"약사　숲에 슬라임이 {Arena.Count(2)}마리 남았어요. 분열하기 전에 서두르세요!");
        else
        {
            gelQuest = 2;
            Potions += 2;
            Say($"약사　이끼 점액 한 병, 잘 받았어요. 회복약 두 병을 챙겨 드렸어요. 이제 {Potions}병이네요.");
        }
    }
}
