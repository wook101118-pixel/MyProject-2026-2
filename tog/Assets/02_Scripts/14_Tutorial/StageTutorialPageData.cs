using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class StageTutorialPage
{
    [Header("페이지 내용")]
    [SerializeField] private Sprite image;
    [SerializeField] private string title = "새 튜토리얼";
    [TextArea(5, 12)]
    [SerializeField] private string body = "설명 내용을 입력하세요.";

    public Sprite Image => image;
    public string Title => title;
    public string Body => body;
}

[CreateAssetMenu(
    fileName = "Stage Tutorial Page Data",
    menuName = "GameData/Tutorial/Stage Tutorial Page Data")]
public sealed class StageTutorialPageData : ScriptableObject
{
    [Tooltip("목록의 + 버튼으로 페이지를 추가하면 이전/다음 버튼으로 넘길 수 있습니다.")]
    [SerializeField] private List<StageTutorialPage> pages = new List<StageTutorialPage>();

    public int PageCount => pages != null ? pages.Count : 0;
    public IReadOnlyList<StageTutorialPage> Pages => pages;

    public bool TryGetPage(int index, out StageTutorialPage page)
    {
        page = null;
        if (pages == null || index < 0 || index >= pages.Count)
        {
            return false;
        }

        page = pages[index];
        return page != null;
    }
}
