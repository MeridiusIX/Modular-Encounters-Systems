using System.Collections.Generic;
using System.Xml.Serialization;
using System;
using System.Linq;

namespace ModularEncountersSystems.Files
{
    public class TextComponentCollection
    {
        [XmlElement("TextComponent")]
        public List<TextComponent> TextComponents;

        [XmlIgnore]
        public string name = "";
        private static readonly Random _random = new Random();
        public string SelectRandomTextComponent()
        {
            int totalWeight = TextComponents.Sum(x => x.Weight);

            if (totalWeight <= 0)
                return "";

            int randomNumber = _random.Next(totalWeight);

            foreach (var component in TextComponents)
            {
                randomNumber -= component.Weight;

                if (randomNumber < 0)
                    return component.Text;
            }

            return "";
        }
    }

    public class TextComponent
    {
        [XmlAttribute("Text")]
        public string Text;

        [XmlAttribute("Weight")]
        public int Weight;
    }
}
