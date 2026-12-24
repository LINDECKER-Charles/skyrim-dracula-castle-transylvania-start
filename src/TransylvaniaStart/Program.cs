using System.CommandLine;
using TransylvaniaStart.Cli;

var mo2Ini = new Option<string?>("--mo2-ini")
{
    Description = "Chemin de ModOrganizer.ini (défaut : instance globale MO2 gérant Skyrim SE avec Dracula's Castle).",
    Recursive = true,
};
var profile = new Option<string?>("--profile")
{
    Description = "Profil MO2 à lire (défaut : selected_profile de l'instance).",
    Recursive = true,
};

var root = new RootCommand("Génère DraculasCastleTransylvaniaStart.esp (patch ESL) et ses scripts Papyrus : Dracula's Castle en Transylvanie dès le début.");
root.Options.Add(mo2Ini);
root.Options.Add(profile);

void Verb(string name, string description, Func<Commands, int> verb)
{
    var command = new Command(name, description);
    command.SetAction(parse => Commands.Run(new CliArguments(parse.GetValue(mo2Ini), parse.GetValue(profile)), verb));
    root.Subcommands.Add(command);
}

Verb("env", "Détecte MO2, le profil, le jeu, le mod Dracula's Castle et la chaîne Papyrus (lecture seule).", c => c.Env());
Verb("stage", "Copie DraculasCastle.esp dans work/original/ et extrait les sources Papyrus vanilla dans work/papyrus/vanilla/.", c => c.Stage());
Verb("build", "Génère le plugin ESL et compile src/Papyrus vers dist/Dracula's Castle - Transylvania Start/, puis vérifie.", c => c.Build());
Verb("verify", "Relit dist/ et contrôle masters, ESL, en-tête, origine des records, ITM et scripts.", c => c.Verify());
Verb("deploy", "Vérifie puis copie dist/Dracula's Castle - Transylvania Start/ vers le dossier mods de MO2 (sans l'activer).", c => c.Deploy());
Verb("package", "Archive dist/Dracula's Castle - Transylvania Start/ vers artifacts/DraculasCastleTransylvaniaStart-<version>.zip et écrit SHA256SUMS.txt (sans MO2 ni jeu).", c => c.Package());
Verb("version", "Affiche la version du patch, source unique du nom de l'archive, du tag et de la section du CHANGELOG.", _ => Commands.Version());

return root.Parse(args).Invoke();
