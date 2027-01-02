using Kram.Core.Chess;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Core.Syncing;
using Kram.Tests.Support;

namespace Kram.Tests;

// Two or three devices that really talk to each other, over this computer's own network.
public sealed class SyncTests : IAsyncDisposable
{
    private readonly TestClock clock = new();
    private readonly List<TestDevice> others = [];
    private readonly TestDevice desk;
    private readonly TestDevice phone;

    public SyncTests()
    {
        this.desk = new TestDevice("desk", this.clock);
        this.phone = new TestDevice("phone", this.clock);
    }

    public async ValueTask DisposeAsync()
    {
        await this.desk.DisposeAsync();
        await this.phone.DisposeAsync();
        foreach (var device in this.others)
        {
            await device.DisposeAsync();
        }
    }

    [Fact]
    public async Task After_linking_both_have_the_notes_cards_and_answers_of_both()
    {
        var menhir = this.desk.Write("Menhir", "A standing stone.");
        var dolmen = this.phone.Write("Dolmen", "A stone table.");
        var card = this.phone.Cards.Add(dolmen.Id, new CardDraft("What?", "A table"));
        this.phone.Answers.Add(new GivenAnswer(card.Id, Answer.Good, this.clock.GetUtcNow()));

        await this.desk.LinkWithAsync(this.phone);

        Assert.Equal("A standing stone.", this.phone.TextOf(menhir.Id));
        Assert.Equal("A stone table.", this.desk.TextOf(dolmen.Id));
        Assert.Single(this.desk.Cards.Of(dolmen.Id));
        Assert.Single(this.desk.Answers.ByCard[card.Id]);
        this.AssertSame();
        Assert.Equal("phone", Assert.Single(this.desk.Devices.All).Name);
        Assert.NotNull(this.phone.Devices.Find("desk")!.LastSync);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task It_does_not_matter_who_calls(bool isDeskCalling)
    {
        var id = await this.ShareAsync("One. Two. Three.");
        this.desk.Rewrite(id, "One here. Two. Three.");
        this.phone.Rewrite(id, "One. Two. Three there.");

        await (isDeskCalling ? this.desk.SyncWithAsync(this.phone) : this.phone.SyncWithAsync(this.desk));

        Assert.Equal("One here. Two. Three there.", this.desk.TextOf(id));
        this.AssertSame();
        Assert.Empty(this.desk.Versions.All);
    }

    [Fact]
    public async Task Notes_on_different_positions_of_one_game_come_together_and_so_do_the_tries()
    {
        const string Before = "```pgn\n1. e4 e5 2. Nf3 Nc6 3. Bb5 a6\n```";
        var id = await this.ShareAsync(Before);
        this.desk.Rewrite(id, Before.Replace("e4 ", "e4 {Mine} ", StringComparison.Ordinal));
        this.phone.Rewrite(id, Before.Replace("Bb5 ", "Bb5 {Yours} ", StringComparison.Ordinal));
        new MoveMemory(this.desk.Answers, this.clock).Add(Position.Start, isFound: false);
        var there = new MoveMemory(this.phone.Answers, this.clock);
        Assert.Equal(1, there.NeedFor(Position.Start));

        await this.desk.SyncWithAsync(this.phone);

        Assert.Equal("```pgn\n1. e4 {Mine} e5 2. Nf3 Nc6 3. Bb5 {Yours} a6\n```", this.phone.TextOf(id));
        Assert.True(there.NeedFor(Position.Start) > 1);
        this.AssertSame();
        Assert.Empty(this.desk.Versions.All);
    }

    [Fact]
    public async Task Type_and_description_reach_the_other_device_next_to_a_new_text()
    {
        var id = await this.ShareAsync("One. Two.");
        this.desk.Describe(id, NoteKind.Question, "What comes after two");
        this.phone.Rewrite(id, "One. Two. #counting");

        await this.desk.SyncWithAsync(this.phone);

        var note = this.phone.Notebook.Find(id)!;
        Assert.Equal((NoteKind.Question, "What comes after two", "One. Two. #counting"), (note.Kind, note.Description, note.Text));
        Assert.Equal(["counting"], this.desk.Notebook.Find(id)!.Tags);
        this.AssertSame();
        Assert.Empty(this.desk.Versions.All);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Changes_in_the_same_place_wait_for_a_decision_that_then_counts_everywhere(bool isDeskCalling)
    {
        var id = await this.ShareAsync("One. Two.");
        this.desk.Rewrite(id, "One here. Two.");
        this.phone.Rewrite(id, "One there. Two. Three.");
        await (isDeskCalling ? this.desk.SyncWithAsync(this.phone) : this.phone.SyncWithAsync(this.desk));

        Assert.Equal("One there. Two. Three.", this.desk.TextOf(id));
        this.AssertSame();
        var version = Assert.Single(this.desk.Versions.Of(id));
        Assert.Equal("desk", version.Device);
        Assert.Equal("One here. Two. Three.", version.Note!.Text);

        await this.desk.SyncWithAsync(this.phone);
        Assert.Single(this.phone.Versions.All);

        this.phone.Rewrite(id, version.Note.Text);
        this.phone.Versions.Delete(version.Id);
        await this.desk.SyncWithAsync(this.phone);
        Assert.Empty(this.desk.Versions.All);
        Assert.Equal("One here. Two. Three.", this.desk.TextOf(id));
        this.AssertSame();
    }

    [Fact]
    public async Task What_is_deleted_on_one_device_disappears_on_the_other()
    {
        var id = await this.ShareAsync("One.");
        var card = this.desk.Cards.Add(id, new CardDraft("q", "a"));
        await this.desk.SyncWithAsync(this.phone);

        this.phone.Cards.Delete(card.Id);
        this.phone.Notebook.Delete(id);
        await this.desk.SyncWithAsync(this.phone);

        Assert.Null(this.desk.Notebook.Find(id));
        Assert.Empty(this.desk.Cards.All);
        this.AssertSame();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Deleted_here_and_changed_there_stays_and_asks(bool isDeskCalling)
    {
        var id = await this.ShareAsync("One.");
        var card = this.desk.Cards.Add(id, new CardDraft("q", "a"));
        await this.desk.SyncWithAsync(this.phone);

        this.desk.Cards.Delete(card.Id);
        this.desk.Notebook.Delete(id);
        this.phone.Rewrite(id, "One. Two.");
        await (isDeskCalling ? this.desk.SyncWithAsync(this.phone) : this.phone.SyncWithAsync(this.desk));

        Assert.Equal("One. Two.", this.desk.TextOf(id));
        Assert.Single(this.desk.Cards.All);
        Assert.True(Assert.Single(this.phone.Versions.Of(id)).IsDeletion);
        Assert.Equal("desk", this.phone.Versions.Of(id)[0].Device);
        this.AssertSame();
    }

    [Fact]
    public async Task A_new_card_for_a_note_that_was_deleted_elsewhere_keeps_the_note()
    {
        var id = await this.ShareAsync("One.");
        this.desk.Notebook.Delete(id);
        this.phone.Cards.Add(id, new CardDraft("q", "a"));
        await this.desk.SyncWithAsync(this.phone);

        Assert.NotNull(this.desk.Notebook.Find(id));
        Assert.Single(this.desk.Cards.Of(id));
        Assert.Single(this.desk.Versions.Of(id));
        this.AssertSame();
    }

    [Fact]
    public async Task Files_that_are_gone_or_damaged_come_back_instead_of_disappearing_everywhere()
    {
        var gone = await this.ShareAsync("One.");
        var damaged = this.desk.Write("Damaged", "Two.");
        await this.desk.SyncWithAsync(this.phone);
        var files = Directory.GetFiles(Path.Combine(this.desk.Path, "notes"), "*.kram");
        Assert.Equal(2, files.Length);
        File.Delete(files[0]);
        await File.WriteAllTextAsync(files[1], "nonsense");

        var broken = this.Create("desk", this.desk.Path);
        Assert.Empty(broken.Notebook.All);
        await broken.SyncWithAsync(this.phone);

        Assert.Equal("One.", broken.TextOf(gone));
        Assert.Equal("Two.", broken.TextOf(damaged.Id));
        Assert.Equal(2, this.phone.Notebook.All.Count);
    }

    [Fact]
    public async Task An_old_backup_does_not_undo_what_was_written_since()
    {
        var id = await this.ShareAsync("One.");
        var backup = Directory.CreateTempSubdirectory("kram-backup").FullName;
        TestDevice.Copy(this.desk.Path, backup);
        this.desk.Rewrite(id, "One. Two.");
        var later = this.desk.Write("Later", "New.");
        await this.desk.SyncWithAsync(this.phone);

        var restored = this.Create("desk", backup);
        Directory.Delete(backup, recursive: true);
        await this.phone.SyncWithAsync(restored);

        Assert.Equal("One. Two.", this.phone.TextOf(id));
        Assert.Equal("One. Two.", restored.TextOf(id));
        Assert.Equal("New.", restored.TextOf(later.Id));
        Assert.Empty(restored.Versions.All);
    }

    [Fact]
    public async Task Answers_given_on_both_devices_all_count()
    {
        var id = await this.ShareAsync("One.");
        var card = this.desk.Cards.Add(id, new CardDraft("q", "a"));
        await this.desk.SyncWithAsync(this.phone);
        this.desk.Answers.Add(new GivenAnswer(card.Id, Answer.Hard, this.clock.GetUtcNow()));
        this.clock.PassDays(1);
        this.phone.Answers.Add(new GivenAnswer(card.Id, Answer.Good, this.clock.GetUtcNow()));
        await this.phone.SyncWithAsync(this.desk);

        Assert.Equal([Answer.Hard, Answer.Good], this.desk.Answers.ByCard[card.Id].Select(given => given.Answer));
        this.AssertSame();
    }

    [Fact]
    public async Task What_is_written_while_two_devices_talk_is_neither_lost_nor_a_conflict()
    {
        var id = await this.ShareAsync("One. Two.");
        this.desk.Rewrite(id, "One here. Two.");
        this.phone.Rewrite(id, "One. Two there.");
        var looks = 0;
        this.desk.Shared.Looking += (_, _) =>
        {
            if (++looks == 2)
            {
                this.desk.Rewrite(id, "One here and now. Two.");
            }
        };

        await this.desk.SyncWithAsync(this.phone);
        Assert.Equal("One here and now. Two.", this.desk.TextOf(id));
        await this.desk.SyncWithAsync(this.phone);

        Assert.Equal("One here and now. Two there.", this.phone.TextOf(id));
        this.AssertSame();
        Assert.Empty(this.desk.Versions.All);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Wherever_the_connection_breaks_the_next_one_puts_everything_right(bool isDeskCallingNext)
    {
        for (var bytes = 200; bytes < 9000; bytes += 230)
        {
            var (here, there) = (this.Create($"desk{bytes}"), this.Create($"phone{bytes}"));
            var both = here.Write("Both", "One. Two. Three.");
            var gone = here.Write("Gone", "Away.");
            await here.LinkWithAsync(there);
            here.Rewrite(both.Id, "One here. Two. Three.");
            there.Rewrite(both.Id, "One. Two. Three there.");
            there.Notebook.Delete(gone.Id);
            var fresh = there.Write("Fresh", "New.");

            await here.SyncWithAsync(there, bytes);
            await (isDeskCallingNext ? here.SyncWithAsync(there) : there.SyncWithAsync(here));

            Assert.Equal("One here. Two. Three there.", here.TextOf(both.Id));
            Assert.Equal("New.", here.TextOf(fresh.Id));
            Assert.Null(here.Notebook.Find(gone.Id));
            Assert.Empty(here.Versions.All);
            Assert.Equal(here.Mark, there.Mark);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Three_devices_end_up_the_same_whatever_happens_in_whatever_order(uint part)
    {
        for (var seed = part * 2; seed < (part + 1) * 2; seed++)
        {
            var dice = new Dice(seed);
            TestDevice[] devices = [this.Create($"a{seed}"), this.Create($"b{seed}"), this.Create($"c{seed}")];
            await devices[0].LinkWithAsync(devices[1]);
            await devices[1].LinkWithAsync(devices[2]);
            await devices[0].LinkWithAsync(devices[2]);
            for (var turn = 0; turn < 40; turn++)
            {
                await DoSomethingAsync(devices, dice, turn);
            }

            for (var round = 0; round < 3; round++)
            {
                await devices[0].SyncWithAsync(devices[1]);
                await devices[1].SyncWithAsync(devices[2]);
                await devices[2].SyncWithAsync(devices[0]);
            }

            Assert.Equal(devices[0].Mark, devices[1].Mark);
            Assert.Equal(devices[1].Mark, devices[2].Mark);
            Assert.All(devices, device => Assert.All(device.Cards.All, card => Assert.NotNull(device.Notebook.Find(card.NoteId))));
        }
    }

    [Fact]
    public async Task Only_someone_with_the_code_and_with_permission_gets_in()
    {
        this.desk.Write("Secret");
        await Assert.ThrowsAsync<SyncException>(() => this.phone.Hub.LinkAsync("nonsense", TestContext.Current.CancellationToken));

        using (var refused = this.desk.Hub.Invite(_ => Task.FromResult(false)))
        {
            var refusal = await Assert.ThrowsAsync<SyncException>(() => this.phone.Hub.LinkAsync(TestDevice.Nearby(refused.Code), TestContext.Current.CancellationToken));
            Assert.Equal(SyncProblem.Refused, refusal.Problem);
        }

        using (var guessed = this.desk.Hub.Invite(_ => Task.FromResult(true)))
        {
            var wrong = TestDevice.Nearby(guessed.Code)[..^4] + "0000";
            await Assert.ThrowsAsync<SyncException>(() => this.phone.Hub.LinkAsync(wrong, TestContext.Current.CancellationToken));
            this.desk.HubClock.Pass(Invitation.Lifetime);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => guessed.Linked);
            await Assert.ThrowsAsync<SyncException>(() => this.phone.Hub.LinkAsync(TestDevice.Nearby(guessed.Code), TestContext.Current.CancellationToken));
        }

        Assert.Empty(this.phone.Notebook.All);
        Assert.Empty(this.phone.Devices.All);
        Assert.Empty(this.desk.Devices.All);
    }

    [Fact]
    public async Task A_removed_device_gets_nothing_more()
    {
        await this.ShareAsync("One.");
        this.desk.Devices.Remove("phone");
        this.desk.Write("Later");

        await Assert.ThrowsAsync<SyncException>(() => this.phone.SyncWithAsync(this.desk));

        Assert.Single(this.phone.Notebook.All);
        Assert.Single(this.phone.Devices.All);
    }

    [Fact]
    public void A_beacon_says_something_only_to_linked_devices()
    {
        var link = new LinkedDevice("phone", "Phone", new byte[32], string.Empty, 0);
        var beacon = Beacon.Create("phone", 4711, [link with { Id = "desk" }]);
        Assert.Equal(4711, Beacon.Recognise(beacon, [link])!.Value.Port);
        Assert.Null(Beacon.Recognise(beacon, [link with { Id = "desk" }]));
        Assert.Null(Beacon.Recognise(beacon, [link with { Key = "another key"u8.ToArray() }]));
    }

    private static async Task DoSomethingAsync(TestDevice[] devices, Dice dice, int turn)
    {
        var device = dice.Pick(devices);
        var notes = device.Notebook.All.OrderBy(note => note.Id, StringComparer.Ordinal).ToList();
        var action = dice.Roll(9);
        if (action < 2 || notes.Count == 0)
        {
            device.Write($"Note {turn}", "One. Two. Three.");
            return;
        }

        var note = dice.Pick(notes);
        switch (action)
        {
            case 2 or 3:
                device.Rewrite(note.Id, $"{note.Text} {device.Name} {turn}.");
                break;
            case 4:
                foreach (var card in device.Cards.Of(note.Id))
                {
                    device.Cards.Delete(card.Id);
                }

                device.Versions.DeleteOf(note.Id);
                device.Notebook.Delete(note.Id);
                break;
            case 5:
                device.Cards.Add(note.Id, new CardDraft($"q{turn}", "a"));
                break;
            case 6:
                device.Describe(note.Id, (NoteKind)dice.Roll(5), $"{device.Name} {turn}");
                break;
            default:
                var other = dice.Pick([.. devices.Where(other => other != device)]);
                await device.SyncWithAsync(other);
                break;
        }
    }

    private TestDevice Create(string name, string? copyOf = null)
    {
        var device = new TestDevice(name, this.clock, copyOf);
        this.others.Add(device);
        return device;
    }

    private async Task<string> ShareAsync(string text)
    {
        var note = this.desk.Write("Shared", text);
        await this.desk.LinkWithAsync(this.phone);
        return note.Id;
    }

    private void AssertSame() => Assert.Equal(this.desk.Mark, this.phone.Mark);
}
