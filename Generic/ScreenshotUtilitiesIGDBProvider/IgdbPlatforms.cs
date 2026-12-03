using Playnite.SDK.Models;
using System;
using System.Collections.Generic;

namespace ScreenshotUtilitiesIGDBProvider
{
    /// <summary>
    /// Maps Playnite platforms (by specification id, else by name) to IGDB platforms.
    /// </summary>
    internal static class IgdbPlatforms
    {
        // Keys: Playnite's Emulation\Platforms.yaml ids; values: IGDB platform slugs.
        internal static readonly IReadOnlyDictionary<string, string[]> SlugsBySpecificationId = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["3do"] = ["3do"],
            ["adobe_flash"] = ["browser"],
            ["amstrad_cpc"] = ["acpc"],
            ["apple_2"] = ["appleii"],
            ["arcade"] = ["arcade"],
            ["arduboy"] = ["arduboy"],
            ["atari_2600"] = ["atari2600"],
            ["atari_5200"] = ["atari5200"],
            ["atari_7800"] = ["atari7800"],
            ["atari_8bit"] = ["atari8bit"],
            ["atari_jaguar"] = ["jaguar", "atari-jaguar-cd"],
            ["atari_lynx"] = ["lynx"],
            ["atari_st"] = ["atari-st"],
            ["bandai_wonderswan"] = ["wonderswan"],
            ["bandai_wonderswan_color"] = ["wonderswan-color"],
            ["coleco_vision"] = ["colecovision"],
            ["commodore_64"] = ["c64"],
            ["commodore_amiga"] = ["amiga"],
            ["commodore_amiga_cd32"] = ["amiga-cd32"],
            ["commodore_pet"] = ["cpet"],
            ["commodore_plus4"] = ["c-plus-4"],
            ["commodore_vci20"] = ["vic-20"],
            ["fairchild_channelf"] = ["fairchild-channel-f"],
            ["macintosh"] = ["mac"],
            ["magnavox_odyssey_2"] = ["odyssey-2-slash-videopac-g7000"],
            ["mattel_intellivision"] = ["intellivision"],
            ["microsoft_msx"] = ["msx"],
            ["microsoft_msx2"] = ["msx2"],
            ["nec_pc88"] = ["pc-8800-series"],
            ["nec_pc98"] = ["pc-9800-series"],
            ["nec_pcfx"] = ["pc-fx"],
            ["nec_supergrafx"] = ["supergrafx"],
            ["nec_turbografx_16"] = ["turbografx16--1"],
            ["nec_turbografx_cd"] = ["turbografx-16-slash-pc-engine-cd"],
            ["nintendo_3ds"] = ["3ds", "new-3ds"],
            ["nintendo_64"] = ["n64", "64dd"],
            ["nintendo_ds"] = ["nds"],
            ["nintendo_dsi"] = ["nintendo-dsi"],
            ["nintendo_famicom_disk"] = ["fds"],
            ["nintendo_gameandwatch"] = ["g-and-w"],
            ["nintendo_gameboy"] = ["gb"],
            ["nintendo_gameboyadvance"] = ["gba"],
            ["nintendo_gameboycolor"] = ["gbc"],
            ["nintendo_gamecube"] = ["ngc"],
            ["nintendo_nes"] = ["nes", "famicom"],
            ["nintendo_super_nes"] = ["snes", "sfam"],
            ["nintendo_switch"] = ["switch"],
            ["nintendo_switch2"] = ["switch-2"],
            ["nintendo_virtualboy"] = ["virtualboy"],
            ["nintendo_wii"] = ["wii"],
            ["nintendo_wiiu"] = ["wiiu"],
            ["pc_dos"] = ["dos"],
            ["pc_linux"] = ["linux"],
            ["pc_windows"] = ["win"],
            ["philips_cdi"] = ["philips-cdi"],
            ["pokemon_mini"] = ["pokemon-mini"],
            ["sega_32x"] = ["sega32"],
            ["sega_cd"] = ["sega-cd"],
            ["sega_dreamcast"] = ["dc"],
            ["sega_gamegear"] = ["gamegear"],
            ["sega_genesis"] = ["genesis-slash-megadrive"],
            ["sega_mastersystem"] = ["sms"],
            ["sega_saturn"] = ["saturn"],
            ["sega_sg1000"] = ["sg1000"],
            ["sharp_x1"] = ["x1"],
            ["sharp_x68000"] = ["sharp-x68000"],
            ["sinclair_zx81"] = ["sinclair-zx81"],
            ["sinclair_zxspectrum"] = ["zxs"],
            ["sinclair_zxspectrum3"] = ["zxs"],
            ["snk_neogeo_aes"] = ["neogeoaes"],
            ["snk_neogeo_cd"] = ["neo-geo-cd"],
            ["snk_neogeopocket"] = ["neo-geo-pocket"],
            ["snk_neogeopocket_color"] = ["neo-geo-pocket-color"],
            ["sony_playstation"] = ["ps"],
            ["sony_playstation2"] = ["ps2"],
            ["sony_playstation3"] = ["ps3"],
            ["sony_playstation4"] = ["ps4--1"],
            ["sony_playstation5"] = ["ps5"],
            ["sony_psp"] = ["psp"],
            ["sony_vita"] = ["psvita"],
            ["thomson_mo5"] = ["thomson-mo5"],
            ["vectrex"] = ["vectrex"],
            ["watara_supervision"] = ["watara-slash-quickshot-supervision"],
            ["xbox"] = ["xbox"],
            ["xbox360"] = ["xbox360"],
            ["xbox_one"] = ["xboxone"],
            ["xbox_series"] = ["series-x-s"],
        };

        internal static bool Matches(Platform platform, IgdbPlatform igdbPlatform)
        {
            if (platform == null || igdbPlatform == null)
            {
                return false;
            }

            if (platform.SpecificationId != null
                && SlugsBySpecificationId.TryGetValue(platform.SpecificationId, out var slugs)
                && Array.Exists(slugs, s => string.Equals(s, igdbPlatform.Slug, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            var name = IgdbLookup.Normalize(platform.Name);

            return name != null && (name == IgdbLookup.Normalize(igdbPlatform.Name) || name == IgdbLookup.Normalize(igdbPlatform.Abbreviation));
        }
    }
}
