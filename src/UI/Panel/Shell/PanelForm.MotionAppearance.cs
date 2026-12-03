using System.Windows.Forms;

namespace XGameToolkitApp
{
    internal partial class PanelForm
    {
        private MotionAppearancePanel motionAppearance;
        private void BuildMotionAppearance(Control parent)
        {
            motionAppearance=new MotionAppearancePanel(gameMode.ActivePreset);
            motionAppearance.Applied+=delegate{if(xgametoolkitCore!=null&&!xgametoolkitCore.IsDisposed)xgametoolkitCore.RefreshVisual();};
            parent.Controls.Add(motionAppearance);
        }
    }
}
