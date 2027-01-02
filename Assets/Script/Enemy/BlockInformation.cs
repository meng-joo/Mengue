using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class BlockInformation
{
    public int _x;
    public int _z;

    public bool isStore = false;
    public bool isCommon_Enemy = false;
    public bool is_Boss = false;
    public bool is_Stair = false;
    public bool is_Setting = false;

    // 집의 퀘스트 게시판, 동굴의 상자·행운·이벤트 칸 (보스 칸은 is_Boss)
    public bool is_Quest = false;
    public bool is_Chest = false;
    public bool is_Luck = false;
    public bool is_Event = false;

    /// <summary>이름표 뒤에 덧붙는 글자 (보스 칸의 남은 시간).</summary>
    public string note = "";

    /// <summary>코드로 만든 칸이면 그 종류 (<see cref="SpecialTiles.Kind"/>). 씬의 블록(상점·설정·계단)이면 -1.</summary>
    public int tile = -1;
    /// <summary>아직 쓸 수 없는 칸이면 열리는 조건. 쓸 수 있으면 null.</summary>
    public string locked;

    public BlockInformation(BlockInformation _b)
    {
        int x = _b._x;
        int z = _b._z;

        bool isStore = _b.isStore;
        bool isCommon_Enemy = _b.isCommon_Enemy;
        bool is_Boss = _b.is_Boss;
        bool is_Stair = _b.is_Stair;
        bool is_Setting = _b.is_Setting;
    }
    public BlockInformation()
    {
        int x = 0;
        int z = 0;

        bool isStore = false;
        bool isCommon_Enemy = false;
        bool is_Boss = false;
        bool is_Stair = false;
        bool is_Setting = false;
    }
}
