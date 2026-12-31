namespace Kram.Core.Models;

// What Kram works with: the program that runs models, models that write, and one that compares what texts mean.
public sealed record ModelCatalog(string ProgramVersion, CheckedFile Program, IReadOnlyList<LocalModel> Writers, LocalModel Comparer)
{
    private const string Models = "https://huggingface.co/";
    private const long SmallMemory = 12_000_000_000;

    // A new version comes with a new Kram, so nothing is looked up on the internet in between.
    public static ModelCatalog Current { get; } = new(
        "b13368",
        new CheckedFile("https://github.com/ggml-org/llama.cpp/releases/download/b13368/llama-b13368-bin-win-vulkan-x64.zip", "77549767d85ad0fa04d8c5823394baad7b24ee032e2f444b065c65d51e125a07", 30_696_248),
        [
            new LocalModel("gemma-4-e2b", "Gemma 4 E2B", new CheckedFile($"{Models}google/gemma-4-E2B-it-qat-q4_0-gguf/resolve/675cff42a74c774d6cb76f76d8eacb49b48c9b93/gemma-4-E2B_q4_0-it.gguf", "fa401b55b07ee70a54c6dae3903c783a6e65064312529ea57175cb5f8dec6634", 3_349_516_256)),
            new LocalModel("gemma-4-e4b", "Gemma 4 E4B", new CheckedFile($"{Models}google/gemma-4-E4B-it-qat-q4_0-gguf/resolve/4b4a2c1d584be7264f87aac328a1bc739ce81b6c/gemma-4-E4B_q4_0-it.gguf", "676c35070db6dbe52f93e9c864ee0fba4eddea94b9c875d9cb10daff453fbaee", 5_154_941_280)),
            new LocalModel("gemma-4-12b", "Gemma 4 12B", new CheckedFile($"{Models}google/gemma-4-12B-it-qat-q4_0-gguf/resolve/29d097773436b69ff9feafd636ab4cf873786537/gemma-4-12b-it-qat-q4_0.gguf", "93567e57a8fe10b23569b9d9ec38cd005deedf71e29477c421a4b83f418a538b", 6_975_879_296)),
        ],
        new LocalModel("bge-m3", "bge-m3", new CheckedFile($"{Models}gpustack/bge-m3-GGUF/resolve/2d48f1737679ad900d5c26c5aad5410e9c70fdca/bge-m3-FP16.gguf", "daec91ffb5dd0c27411bd71f29932917c49cf529a641d0168496c3a501e3062c", 1_157_671_200)));

    public LocalModel SuggestWriter(long memory) => this.Writers[memory < SmallMemory ? 0 : Math.Min(1, this.Writers.Count - 1)];
}
