using Newtonsoft.Json;
using System.Collections.Generic;

namespace ScreenshotUtilitiesIGDBProvider
{
    internal sealed class IgdbGame
    {
        [JsonProperty("alternative_names")]
        public List<IgdbAlternativeName> AlternativeNames { get; set; }

        [JsonProperty("first_release_date")]
        public long? FirstReleaseDate { get; set; }

        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("platforms")]
        public List<IgdbPlatform> Platforms { get; set; }

        [JsonProperty("release_dates")]
        public List<IgdbReleaseDate> ReleaseDates { get; set; }

        [JsonProperty("screenshots")]
        public List<IgdbScreenshot> Screenshots { get; set; }
    }

    internal sealed class IgdbPlatform
    {
        [JsonProperty("abbreviation")]
        public string Abbreviation { get; set; }

        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("slug")]
        public string Slug { get; set; }
    }

    internal sealed class IgdbScreenshot
    {
        [JsonProperty("image_id")]
        public string ImageId { get; set; }
    }

    internal sealed class IgdbAlternativeName
    {
        [JsonProperty("name")]
        public string Name { get; set; }
    }

    internal sealed class IgdbReleaseDate
    {
        [JsonProperty("platform")]
        public long? Platform { get; set; }

        [JsonProperty("y")]
        public int? Y { get; set; }
    }

    internal sealed class IgdbToken
    {
        [JsonProperty("access_token")]
        public string AccessToken { get; set; }

        [JsonProperty("expires_in")]
        public long ExpiresIn { get; set; }
    }
}
