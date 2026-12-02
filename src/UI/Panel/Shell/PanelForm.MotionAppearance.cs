using System.Windows.Forms;

namespace XGameApp
{
    internal partial class PanelForm
    {
        private MotionAppearancePanel motionAppearance;
        private void BuildMotionAppearance(Control parent)
        {
            motionAppearance=new MotionAppearancePanel(gameMode.ActivePreset);
            motionAppearance.Applied+=delegate{if(xgameCore!=null&&!xgameCore.IsDisposed)xgameCore.RefreshVisual();};
            parent.Controls.Add(motionAppearance);
        }
    }
}
