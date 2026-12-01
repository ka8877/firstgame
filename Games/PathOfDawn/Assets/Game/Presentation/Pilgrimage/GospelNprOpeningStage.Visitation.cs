namespace PathOfDawn.Presentation
{
    public sealed partial class GospelNprOpeningStage
    {
        GospelVisitationCast visitCast;

        public GospelVisitationCast VisitationCast
        {
            get
            {
                EnsureContent();
                if (!visitCast)
                {
                    visitCast = content.gameObject.AddComponent<GospelVisitationCast>();
                    visitCast.Bind(content, models["mary"]);
                    AddModel("elizabeth", "Elizabeth");
                    models["elizabeth"].gameObject.SetActive(false);
                    visitCast.SetElizabeth(models["elizabeth"]);
                }
                return visitCast;
            }
        }

        internal GospelNprCharacterView VisitModelFor(string key) =>
            key == "elizabeth" && visitCast && visitCast.Elizabeth && visitCast.Elizabeth.isActiveAndEnabled
                ? visitCast.Elizabeth : null;

        internal void HideVisitCast()
        {
            if (visitCast) visitCast.Hide();
        }
    }
}
