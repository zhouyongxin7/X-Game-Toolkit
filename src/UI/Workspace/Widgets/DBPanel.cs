using System.Windows.Forms;

namespace XGameToolkitApp
{
    internal class DBPanel : Panel
    {
        public DBPanel()
        {
            DoubleBuffered = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Backdrop.AppliesTo(this))
            {
                Backdrop.Paint(e.Graphics, this, e.ClipRectangle);
            }
            else
            {
                base.OnPaintBackground(e);
            }
        }

        protected override void OnScroll(ScrollEventArgs e)
        {
            base.OnScroll(e);
            // 壁纸开启时，滚动只移动子控件的像素，不会重画它们；卡片上旧位置的壁纸
            // 切片会跟着走，造成同一图案在不同高度重复出现。滚动时让子树重画，切片
            // 按可见位置重新取，图案只在真正的壁纸位置出现一次。无壁纸时不额外重画。
            RepaintBackdropTree();
        }

        // 鼠标滚轮滚动走的是 ScrollableControl.OnMouseWheel，它直接移动内容、不会触发
        // Scroll 事件，所以只靠 OnScroll 时，滚轮滚动后壁纸不会重画（"环境"页滚动重叠）。
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            RepaintBackdropTree();
        }

        // 代码里主动滚动（ScrollControlIntoView、设置 AutoScrollPosition）同样不触发
        // Scroll 事件，需要时由调用方调用这里重画。
        internal void RepaintBackdropTree()
        {
            if (Backdrop.Active)
            {
                Invalidate(true);
            }
        }
    }
}
