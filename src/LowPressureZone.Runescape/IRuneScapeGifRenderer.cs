namespace LowPressureZone.Runescape;

public interface IRuneScapeGifRenderer
{
    byte[] Render(RuneScapeMessage message);
}