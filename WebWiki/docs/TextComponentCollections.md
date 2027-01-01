# TextComponentCollections
TextComponentCollections are XML files that carry lists of text bits MES can randomly choose from. A number of them are contained within MES itself, but mods can also add their own. They must be placed into `Data\TextComponentCollections\` and the name of the file is the key used as a variable. For example, `Data\TextComponentCollections\AnimalNouns.xml` is referenced by using `{Pattern.AnimalNouns}` in your MES logic.

```xml
<?xml version="1.0" encoding="utf-16"?>
<TextComponentCollection xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  <TextComponent Text="Buffalo" Weight="100"/>
  <TextComponent Text="Rhinoceros" Weight="100"/>
  <TextComponent Text="Moose" Weight="100"/>
  <TextComponent Text="Stag" Weight="100"/>
  <TextComponent Text="Bear" Weight="100"/>
  <TextComponent Text="Snake" Weight="100"/>
  <TextComponent Text="Elephant" Weight="100"/>
  <TextComponent Text="Mammoth" Weight="100"/>
  <TextComponent Text="Tiger" Weight="100"/>
  <TextComponent Text="Lion" Weight="100"/>
  <TextComponent Text="Panther" Weight="100"/>
  <TextComponent Text="Cheetah" Weight="100"/>
  <TextComponent Text="Cougar" Weight="100"/>
  <TextComponent Text="Wolf" Weight="100"/>
  <TextComponent Text="Coyote" Weight="100"/>
  <TextComponent Text="Mule" Weight="100"/>
  <TextComponent Text="Mouse" Weight="100"/>
  <TextComponent Text="Badger" Weight="100"/>
  <TextComponent Text="Hound" Weight="100"/>
</TextComponentCollection>
```

Higher weight `TextComponent` entries are more likely to be chosen.

## TextComponentCollections Contained within MES
* AnimalNouns
* AurebeshLetter
* AuthorityNouns
* BadAdjectives
* BadNouns
* BaddieNouns
* BirdNouns
* CivilianName
* ColorAdjectives
* ExplorerNouns
* FishNouns
* FunnyAdjectives
* FunnyNouns
* GoodAdjectives
* GoodNouns
* GreekLetter
* HopefulName
* InsectNouns
* JobNouns
* MilitaryNouns
* MinerName
* NatoLetter
* NeutralAdjectives
* NeutralNouns
* OppressorName
* RandomChar
* RandomLetter
* RandomNumber
* Surnames