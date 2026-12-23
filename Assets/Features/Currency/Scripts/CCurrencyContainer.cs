using System; 
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CCurrencyContainer
{
    //골드, 다이아에 해당함
    public int RepliMaterial;
    public int RepliCore;

    //게임 클리어 시 얻는 가챠 티켓
    public int Ticket;

    //마지막 접속 시간
    public long LastTime;

    //방치 보상 (마지막 수령 시각, 지금 구간 시작 시각, 모아 둔 분·물질·코어). CAFKRewardController가 쓴다
    public long AFKClaimTime;
    public long AFKSegmentTime;
    public int AFKMinutes;
    public int AFKMaterial;
    public float AFKCore;

    //가챠 시 중복이 나왔을 때 나오는 조각들

    //게임 내에서 Dictionary 사용됨 
    public Dictionary<Grade, int> CompanionPieceData = new();
    public Dictionary<Grade, int> WeaponPieceData = new();

    //실제 저장은 List로 한다
    [SerializeField] private List<Grade> _companionGrade = new();
    [SerializeField] private List<Grade> _weaponGrade = new();

    [SerializeField] private List<int> _companionPiece = new();
    [SerializeField] private List<int> _weaponPiece = new();
    //생성자
    public CCurrencyContainer()
    {
        CreatePieceData();
    }

    //저장 공간 만들기
    public void CreatePieceData()
    {
        foreach (Grade data in Enum.GetValues(typeof(Grade)))
        {
            CompanionPieceData.Add(data, default);
            WeaponPieceData.Add(data, default);

            _weaponGrade.Add(data);
            _companionGrade.Add(data);

            _weaponPiece.Add(default);
            _companionPiece.Add(default);

        }

    }
      
    /// <summary>
    /// 저장하기 위해 리스트에 동기화, 저장하기 전에 사용
    /// </summary>
    public void ConvertToList()
    {
        ToList(CompanionPieceData, _companionGrade, _companionPiece);
        ToList(WeaponPieceData, _weaponGrade, _weaponPiece); 
    }

    private void ToList(Dictionary<Grade, int> di, List<Grade> grade, List<int> ints)
    {
        int num = 0;

        foreach (var data in di)
        {
            grade[num]= data.Key;
            ints[num] = data.Value;

            num++;
        }
    }
     
    /// <summary>
    /// 로드하기 위해 딕셔너리에 동기화, 로드하기 전에 사용
    /// </summary>
    public void ConvertToDictionary()
    {
        if(CompanionPieceData == null || WeaponPieceData == null)
        {
            Debug.Log("딕셔너리가 널");
            return;
        }

        ToDi(CompanionPieceData, _companionGrade, _companionPiece);
        ToDi(WeaponPieceData, _weaponGrade, _weaponPiece);
        
    }

    private void ToDi(Dictionary<Grade, int> di, List<Grade> grade, List<int> ints)
    {
        for (int i = 0; i < di.Count; i++)
        {
            di[grade[i]] = ints[i];
        }
    }

   
}
