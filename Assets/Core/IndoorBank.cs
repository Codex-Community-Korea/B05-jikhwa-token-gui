public sealed partial class GameClock
{
    string BankLabel(int station)
    {
        switch (station)
        {
            case 0: return Deposit < 0 ? "금화 10개 예금" : "예금 중";
            case 1: return "통장 조회";
            default: return Deposit < 0 ? "출금" : $"금화 {Balance}개 출금";
        }
    }

    void BankService(int station)
    {
        // Balance derives interest from the saved deposit year, even after loading.
        switch (station)
        {
            case 0:
                if (Deposit >= 0)
                    Notify("이미 예금이 있습니다. 출금 후 다시 맡길 수 있어요.");
                else if (Gold < 10)
                    Notify($"예금하려면 금화 {10 - Gold}개가 더 필요합니다.");
                else
                {
                    Gold -= 10;
                    Deposit = Years;
                    Notify($"금화 10개를 맡겼습니다. 첫 이자는 {Years + 10}년에 붙습니다.");
                }
                break;
            case 1:
                if (Deposit < 0)
                    Notify("잔액 0개    /    금화 10개를 맡기면 10년마다 이자 5개가 붙습니다.");
                else
                {
                    int remaining = 10 - (Years - Deposit) % 10;
                    Notify($"잔액 {Balance}개    /    원금 10개 + 이자 {Balance - 10}개    /    다음 이자까지 {remaining}년");
                }
                break;
            case 2:
                if (Deposit < 0)
                    Notify("찾을 예금이 없습니다.");
                else
                {
                    int amount = Balance;
                    Gold += amount;
                    Deposit = -1;
                    Notify($"금화 {amount}개를 찾았습니다.    /    보유 {Gold}개");
                }
                break;
        }
    }
}
