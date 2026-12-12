using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    internal sealed class FrontierInterfaceText : Text
    {
        private string source;
        private string language = FrontierLocale.English;
        private Font latinFont, chineseFont;
        private bool translate;
        private System.Func<string,string> format;

        internal void Bind(Font latin, Font chinese, string preferredLanguage, bool translateText)
        {
            latinFont = latin;
            chineseFont = chinese;
            language = preferredLanguage;
            translate = translateText;
        }

        public override string text
        {
            get => base.text;
            set
            {
                if (source == value) return;
                source = value;
                Render();
            }
        }

        internal void SetLiteral(string value)
        {
            translate = false;
            source = value;
            Render();
        }

        internal void FormatAfterTranslation(System.Func<string,string> formatter)
        {
            format = formatter;
            Render();
        }

        internal void SetLatinFont(Font value)
        {
            latinFont = value;
            Render();
        }

        internal void SetLanguage(string value)
        {
            if (language == value) return;
            language = value;
            if (translate) Render();
        }

        private void Render()
        {
            string displayed = translate ? FrontierLocale.Translate(language, source) : source;
            if (format != null) displayed = format(displayed);
            bool chinese = false;
            if (displayed != null)
                foreach (char glyph in displayed)
                    if (glyph >= '\u2e80' && glyph <= '\uffef')
                    {
                        chinese = true;
                        break;
                    }
            font = chinese ? chineseFont ?? latinFont : latinFont;
            base.text = displayed;
        }
    }
}
