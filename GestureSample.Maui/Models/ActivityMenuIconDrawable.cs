namespace GestureSample.Maui.Models;

public enum ActivityMenuIcon { Logic, Number, Partition, WeightedKeyboard, Settings, Data, AddSubtract, MultiplyDivide, Mixed, LegacySettings }

/// <summary>Small keyboard diagrams, matching the drawn Arrow menu icon.</summary>
public sealed class ActivityMenuIconDrawable(ActivityMenuIcon icon) : IDrawable
{
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;
        canvas.SaveState();
        float scale = Math.Min(dirtyRect.Width, dirtyRect.Height) / 36;
        canvas.Translate(dirtyRect.X + (dirtyRect.Width - 36 * scale) / 2,
            dirtyRect.Y + (dirtyRect.Height - 36 * scale) / 2);
        canvas.Scale(scale, scale);
        canvas.Antialias = true;
        canvas.StrokeSize = 1.2f;
        canvas.StrokeColor = Colors.White;
        canvas.StrokeLineCap = LineCap.Round;
        Color highlight = Color.FromArgb("#FFE06A");
        void Key(float x, float y, float width, float height, bool filled)
        {
            canvas.FillColor = filled ? highlight : Colors.White.WithAlpha(0.18f);
            canvas.FillRoundedRectangle(x, y, width, height, 1);
            canvas.DrawRoundedRectangle(x, y, width, height, 1);
        }

        if (icon == ActivityMenuIcon.Data)
        {
            // Personal record card: an avatar beside the user's saved entries.
            canvas.DrawRoundedRectangle(3, 5, 30, 26, 3);
            canvas.FillColor = highlight;
            canvas.FillCircle(12, 13, 3);
            canvas.FillRoundedRectangle(7, 18, 10, 7, 3);
            canvas.StrokeSize = 1.8f;
            canvas.DrawLine(21, 12, 29, 12);
            canvas.DrawLine(21, 18, 29, 18);
            canvas.DrawLine(21, 24, 26, 24);
        }
        else if (icon is ActivityMenuIcon.AddSubtract or ActivityMenuIcon.MultiplyDivide or ActivityMenuIcon.Mixed)
        {
            void Plus(float x, float y)
            {
                canvas.DrawLine(x - 4, y, x + 4, y);
                canvas.DrawLine(x, y - 4, x, y + 4);
            }
            void Times(float x, float y)
            {
                canvas.DrawLine(x - 3, y - 3, x + 3, y + 3);
                canvas.DrawLine(x - 3, y + 3, x + 3, y - 3);
            }
            void Divide(float x, float y)
            {
                canvas.DrawLine(x - 4, y, x + 4, y);
                canvas.FillColor = highlight;
                canvas.FillCircle(x, y - 4, 1.3f);
                canvas.FillCircle(x, y + 4, 1.3f);
            }
            canvas.StrokeSize = 2;
            if (icon == ActivityMenuIcon.Mixed)
            {
                Plus(10, 10);
                canvas.DrawLine(22, 10, 30, 10);
                Times(10, 26);
                Divide(26, 26);
                canvas.FillColor = highlight;
                canvas.FillCircle(18, 18, 1.5f);
            }
            else
            {
                // Match the exercise's PPW template: whole above two parts.
                canvas.StrokeSize = 1.4f;
                Key(10, 4, 16, 10, false);
                Key(2, 22, 10, 10, false);
                Key(24, 22, 10, 10, false);
                canvas.StrokeSize = 2;
                canvas.StrokeColor = highlight;
                if (icon == ActivityMenuIcon.AddSubtract)
                {
                    Plus(18, 27);
                }
                else
                {
                    Times(18, 27);
                }
            }
        }
        else if (icon == ActivityMenuIcon.Settings)
        {
            // Profile editing, rather than a generic application settings gear.
            canvas.StrokeSize = 1.8f;
            canvas.DrawCircle(14, 11, 5);
            canvas.DrawRoundedRectangle(4, 19, 20, 12, 6);
            canvas.StrokeColor = highlight;
            canvas.StrokeSize = 4;
            canvas.DrawLine(23, 26, 31, 18);
            canvas.StrokeSize = 1.5f;
            canvas.DrawLine(21, 28, 23, 26);
            canvas.DrawLine(28, 17, 32, 21);
        }
        else if (icon == ActivityMenuIcon.LegacySettings)
        {
            // Eight teeth and a clear central hub remain legible at menu size.
            canvas.StrokeSize = 4;
            for (int tooth = 0; tooth < 8; tooth++)
            {
                float angle = tooth * MathF.PI / 4;
                canvas.DrawLine(18 + 10 * MathF.Cos(angle), 18 + 10 * MathF.Sin(angle),
                    18 + 14 * MathF.Cos(angle), 18 + 14 * MathF.Sin(angle));
            }
            canvas.StrokeSize = 3;
            canvas.DrawCircle(18, 18, 10);
            canvas.StrokeColor = highlight;
            canvas.StrokeSize = 2;
            canvas.DrawCircle(18, 18, 4);
        }
        else if (icon == ActivityMenuIcon.WeightedKeyboard)
        {
            // Increasing dot groups show that individual keys carry different values.
            for (int key = 0; key < 4; key++)
            {
                float x = 3 + key * 8;
                Key(x, 17, 6, 16, key is 1 or 3);
                canvas.FillColor = highlight;
                for (int dot = 0; dot <= key; dot++)
                    canvas.FillCircle(x + 3, 12 - dot * 3, 1.1f);
            }
        }
        else if (icon == ActivityMenuIcon.Logic)
        {
            // Two complementary key patterns joined by a transformation arrow.
            for (int key = 0; key < 5; key++)
            {
                Key(4 + key * 6, 4, 4, 9, key is 0 or 2);
                Key(4 + key * 6, 24, 4, 9, key is not (0 or 2));
            }
            canvas.DrawLine(18, 15, 18, 21);
            canvas.DrawLine(15, 18, 18, 21);
            canvas.DrawLine(21, 18, 18, 21);
        }
        else if (icon == ActivityMenuIcon.Number)
        {
            canvas.FillColor = highlight;
            for (int dot = 0; dot < 3; dot++) canvas.FillCircle(10 + dot * 8, 8, 2.4f);
            canvas.DrawLine(13, 15, 23, 15);
            canvas.DrawLine(13, 18, 23, 18);
            for (int key = 0; key < 5; key++) Key(4 + key * 6, 23, 4, 10, key < 3);
        }
        else
        {
            // One quantity split into two groups, with a compact history beneath.
            for (int key = 0; key < 5; key++) Key(3 + key * 6.4f, 4, 4.4f, 9, true);
            for (int key = 0; key < 2; key++) Key(3 + key * 6, 17, 4, 8, true);
            for (int key = 0; key < 3; key++) Key(18 + key * 5, 17, 3.4f, 8, true);
            canvas.DrawLine(7, 30, 16, 30);
            canvas.DrawLine(21, 30, 29, 30);
            canvas.DrawLine(7, 33, 13, 33);
            canvas.DrawLine(21, 33, 27, 33);
        }
        canvas.RestoreState();
    }
}
