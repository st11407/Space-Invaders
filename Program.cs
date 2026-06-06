using SFML.Graphics;
using SFML.System;
using SFML.Window;
using System;
using System.Collections.Generic;
using System.IO;

namespace Brega_Space_invaders
{
    class Program
    {
        // Enum per gestire le diverse schermate del gioco
        enum GameScreen { Iniziale, Gioco, Sconfitta, Vittoria }
        static GameScreen schermataCorrente = GameScreen.Iniziale;

        // Struttura che rappresenta il giocatore con posizione, velocità, vite e punteggio
        struct Giocatore
        {
            public float x, y;
            public float vel;
            public int vite;
            public int punti;
            public bool vivo;
        }

        // Struttura per ogni alieno: posizione, stato di vita e tipo 
        struct Alieno
        {
            public float x, y;
            public bool vivo;
            public int tipo; // 0 = riga bassa, 1 = media, 2 = alta
        }

        // Struttura per i proiettili: posizione, velocità, stato attivo e se sparato dal nemico
        struct Proiettile
        {
            public float x, y;
            public float vel;
            public bool attivo;
            public bool daNemico;
        }

        // Struttura per le barriere difensive: posizione, colpi subiti e stato di vita
        struct Barriera
        {
            public float x, y;
            public int colpiRetti;
            public bool viva;
        }

        // Struttura che raccoglie lo stato globale della partita
        struct Stato
        {
            public bool Sconfitta;
            public bool vinto;
            public int dir;                    // Direzione di movimento degli alieni (+1 destra, -1 sinistra)
            public float velNemici;            // Velocità degli alieni (aumenta ad ogni alieno eliminato)
            public float intervSparoNemici;    // Intervallo di tempo tra uno sparo nemico e l'altro
            public float velProiettileNemico;  // Velocità dei proiettili sparati dai nemici
        }

        // Costanti di configurazione del gioco
        const int larghezza = 800;
        const int altezza = 600;
        const int righeAlieni = 5;
        const int colAlieni = 11;
        const int colpiPerDistruggerBarriera = 4;   // Numero di colpi necessari per distruggere una barriera
        const int halfLarghezzaCannone = 20;         // Metà larghezza del cannone, usata per i limiti di movimento
        const int viteMassime = 5;

        // Oggetti di gioco
        static Giocatore giocatore;
        static Alieno[,] alieni = new Alieno[righeAlieni, colAlieni];
        static List<Proiettile> proiettili = new List<Proiettile>();
        static Barriera[] barriere = new Barriera[4];
        static Stato stato;
        static Random rnd = new Random();
        static int record = 0; // Punteggio più alto raggiunto nella sessione

        // Risorse grafiche: sfondo
        static Texture sfondoTex;
        static Sprite sfondoSprite;
        // Texture e sprite per i 3 tipi di alieni
        static Texture[] alieniTex = new Texture[3];
        static Sprite[] alieniSprite = new Sprite[3];
        // Texture e sprite per i 4 stati di danno delle barriere (integra → quasi distrutta)
        static Texture[] barriereTex = new Texture[4];
        static Sprite[] barriereSprite = new Sprite[4];
        // Texture e sprite della navicella del giocatore
        static Texture navicellaTex;
        static Sprite navicellaSp;
        // Forme rettangolari per i proiettili (usate come fallback o come grafica principale)
        static RectangleShape rettProiettileGiocatore = new RectangleShape(new Vector2f(4, 14));
        static RectangleShape rettProiettileNemico = new RectangleShape(new Vector2f(4, 12));
        static Font font;
        static void Main(string[] args)
        {
            // Creazione della finestra di gioco
            VideoMode mode = new VideoMode(larghezza, altezza);
            RenderWindow finestra = new RenderWindow(mode, "Space Invaders - Brega");
            finestra.Closed += (s, e) => finestra.Close();

            // Colori dei proiettili: blu per il giocatore, rosso per i nemici
            rettProiettileGiocatore.FillColor = Color.Blue;
            rettProiettileNemico.FillColor = Color.Red;

            CaricaTexture();
            InizializzaGioco();

            Clock clock = new Clock();
            bool sparato = false;          // Evita sparo continuo tenendo premuto spazio
            float tempoSparo = 0f;         // Accumulatore di tempo per il ritmo di sparo nemico
            bool respawnPlayer = false;    // Flag per riposizionare il giocatore dopo un colpo

            // game loop principale
            while (finestra.IsOpen)
            {
                float dt = clock.Restart().AsSeconds(); // Delta time per movimento frame-rate indipendente
                finestra.DispatchEvents();

                // schermata iniziale
                if (schermataCorrente == GameScreen.Iniziale)
                {
                    finestra.Clear(Color.Black);
                    if (sfondoSprite != null) finestra.Draw(sfondoSprite);

                    if (font != null)
                    {
                        Text titolo = new Text("SPACE INVADERS", font, 50);
                        titolo.FillColor = Color.Red;
                        FloatRect bTitolo = titolo.GetLocalBounds();
                        titolo.Position = new Vector2f((larghezza - bTitolo.Width) / 2f, 185);
                        finestra.Draw(titolo);

                        Text istr = new Text("Premi il tasto Invio per iniziare", font, 26);
                        istr.FillColor = Color.White;
                        FloatRect bIstr = istr.GetLocalBounds();
                        istr.Position = new Vector2f((larghezza - bIstr.Width) / 2f, 280);
                        finestra.Draw(istr);

                        Text ctrl = new Text("Usa lo spazio per sparare e le frecce per muoverti", font, 20);
                        ctrl.FillColor = Color.White;
                        FloatRect bCtrl = ctrl.GetLocalBounds();
                        ctrl.Position = new Vector2f((larghezza - bCtrl.Width) / 2f, 350);
                        finestra.Draw(ctrl);
                    }

                    finestra.Display();

                    // Avvia la partita alla pressione di Invio
                    if (Keyboard.IsKeyPressed(Keyboard.Key.Return))
                    {
                        InizializzaGioco();
                        schermataCorrente = GameScreen.Gioco;
                    }
                    continue;
                }

                // schermata finale sconfitta
                if (schermataCorrente == GameScreen.Sconfitta)
                {
                    finestra.Clear(Color.Black);
                    if (sfondoSprite != null) finestra.Draw(sfondoSprite);

                    if (font != null)
                    {
                        Text titolo = new Text("SCONFITTA", font, 50);
                        titolo.FillColor = Color.Red;
                        FloatRect bTitolo = titolo.GetLocalBounds();
                        titolo.Position = new Vector2f((larghezza - bTitolo.Width) / 2f, 185);
                        finestra.Draw(titolo);

                        Text punti = new Text("Punteggio: " + giocatore.punti, font, 26);
                        punti.FillColor = Color.White;
                        FloatRect bPunti = punti.GetLocalBounds();
                        punti.Position = new Vector2f((larghezza - bPunti.Width) / 2f, 280);
                        finestra.Draw(punti);

                        Text istr = new Text("Premi R per tornare alla schermata iniziale", font, 20);
                        istr.FillColor = Color.White;
                        FloatRect bIstr = istr.GetLocalBounds();
                        istr.Position = new Vector2f((larghezza - bIstr.Width) / 2f, 350);
                        finestra.Draw(istr);

                        // Mostra "NUOVO RECORD!" se il punteggio attuale supera il record precedente
                        bool nuovoRecord = giocatore.punti >= record && giocatore.punti > 0;
                        Text msgRecord = new Text(nuovoRecord ? "NUOVO RECORD!" : "Record: " + record, font, 24);
                        msgRecord.FillColor = nuovoRecord ? Color.Yellow : Color.White;
                        FloatRect bRecord = msgRecord.GetLocalBounds();
                        msgRecord.Position = new Vector2f((larghezza - bRecord.Width) / 2f, 400);
                        finestra.Draw(msgRecord);
                    }

                    finestra.Display();

                    if (Keyboard.IsKeyPressed(Keyboard.Key.R))
                    {
                        InizializzaGioco();
                        schermataCorrente = GameScreen.Iniziale;
                    }
                    continue;
                }

                // schermata finale vittoria
                if (schermataCorrente == GameScreen.Vittoria)
                {
                    finestra.Clear(Color.Black);
                    if (sfondoSprite != null) finestra.Draw(sfondoSprite);

                    if (font != null)
                    {
                        Text titolo = new Text("HAI VINTO!", font, 50);
                        titolo.FillColor = Color.Green;
                        FloatRect bTitolo = titolo.GetLocalBounds();
                        titolo.Position = new Vector2f((larghezza - bTitolo.Width) / 2f, 185);
                        finestra.Draw(titolo);

                        Text punti = new Text("Punteggio: " + giocatore.punti, font, 26);
                        punti.FillColor = Color.White;
                        FloatRect bPunti = punti.GetLocalBounds();
                        punti.Position = new Vector2f((larghezza - bPunti.Width) / 2f, 280);
                        finestra.Draw(punti);

                        Text istr = new Text("Premi R per tornare alla schermata iniziale", font, 20);
                        istr.FillColor = Color.White;
                        FloatRect bIstr = istr.GetLocalBounds();
                        istr.Position = new Vector2f((larghezza - bIstr.Width) / 2f, 350);
                        finestra.Draw(istr);
                    }

                    finestra.Display();

                    if (Keyboard.IsKeyPressed(Keyboard.Key.R))
                    {
                        InizializzaGioco();
                        schermataCorrente = GameScreen.Iniziale;
                    }
                    continue;
                }

                // input giocatore
                // Movimento a sinistra con limite al bordo sinistro
                if (Keyboard.IsKeyPressed(Keyboard.Key.Left) && giocatore.x > halfLarghezzaCannone)
                    giocatore.x -= giocatore.vel * dt;

                // Movimento a destra con limite al bordo destro
                if (Keyboard.IsKeyPressed(Keyboard.Key.Right) && giocatore.x < larghezza - halfLarghezzaCannone)
                    giocatore.x += giocatore.vel * dt;

                // Sparo: un solo proiettile per pressione (sparato = true finché il tasto è tenuto)
                if (Keyboard.IsKeyPressed(Keyboard.Key.Space) && !sparato)
                {
                    Proiettile p = new Proiettile();
                    p.x = giocatore.x;
                    p.y = giocatore.y - 30; // Parte dalla cima della navicella
                    p.vel = -300f;           // Velocità negativa = verso l'alto
                    p.attivo = true;
                    p.daNemico = false;
                    proiettili.Add(p);
                    sparato = true;
                }
                if (!Keyboard.IsKeyPressed(Keyboard.Key.Space))
                    sparato = false;

                // Aggiorna i proiettili
                for (int i = 0; i < proiettili.Count; i++)
                {
                    Proiettile p = proiettili[i];
                    p.y += p.vel * dt;

                    // Disattiva il proiettile se esce dallo schermo
                    if (p.y < 0 || p.y > altezza)
                        p.attivo = false;
                    proiettili[i] = p;
                }

                // Gestione movimento alieni
                // Tutti gli alieni vivi si spostano nella direzione corrente
                for (int r = 0; r < righeAlieni; r++)
                    for (int c = 0; c < colAlieni; c++)
                        if (alieni[r, c].vivo)
                        {
                            Alieno a = alieni[r, c];
                            a.x += stato.velNemici * stato.dir * dt;
                            alieni[r, c] = a;
                        }

                // Controllo bordo: se un alieno tocca il limite, inversione direzione + scesa di 20px
                bool inverti = false;
                for (int r = 0; r < righeAlieni && !inverti; r++)
                    for (int c = 0; c < colAlieni && !inverti; c++)
                        if (alieni[r, c].vivo)
                        {
                            float ax = alieni[r, c].x;
                            if (stato.dir == 1 && ax > larghezza - 25) inverti = true;
                            if (stato.dir == -1 && ax < 25) inverti = true;
                        }

                if (inverti)
                {
                    stato.dir *= -1; // Inverti direzione
                    for (int r = 0; r < righeAlieni; r++)
                        for (int c = 0; c < colAlieni; c++)
                            if (alieni[r, c].vivo)
                            {
                                Alieno a = alieni[r, c];
                                a.y += 20f; // Gli alieni scendono verso il giocatore
                                alieni[r, c] = a;
                            }
                }

                // Se un alieno raggiunge la linea del giocatore → sconfitta immediata
                for (int r = 0; r < righeAlieni; r++)
                    for (int c = 0; c < colAlieni; c++)
                        if (alieni[r, c].vivo && alieni[r, c].y >= giocatore.y - 20)
                            stato.Sconfitta = true;

                // Spari nemici
                // Un alieno casuale spara a intervalli regolari (l'intervallo si riduce nel tempo)
                tempoSparo += dt;
                if (tempoSparo >= stato.intervSparoNemici)
                {
                    tempoSparo = 0f;

                    // Raccoglie tutti gli alieni vivi e ne sceglie uno a caso
                    List<(int r, int c)> vivi = new List<(int, int)>();
                    for (int r = 0; r < righeAlieni; r++)
                        for (int c = 0; c < colAlieni; c++)
                            if (alieni[r, c].vivo)
                                vivi.Add((r, c));

                    if (vivi.Count > 0)
                    {
                        var (sr, sc) = vivi[rnd.Next(vivi.Count)];
                        Proiettile nemP = new Proiettile();
                        nemP.x = alieni[sr, sc].x;
                        nemP.y = alieni[sr, sc].y + 10; // Parte dal basso dell'alieno
                        nemP.vel = stato.velProiettileNemico;
                        nemP.attivo = true;
                        nemP.daNemico = true;
                        proiettili.Add(nemP);
                    }
                }

                // Collisioni
                for (int i = 0; i < proiettili.Count; i++)
                {
                    Proiettile p = proiettili[i];
                    if (!p.attivo) continue;

                    // Proiettile del giocatore contro gli alieni
                    if (!p.daNemico)
                    {
                        for (int r = 0; r < righeAlieni; r++)
                        {
                            bool colpito = false;
                            for (int c = 0; c < colAlieni; c++)
                            {
                                if (!alieni[r, c].vivo) continue;

                                // Hitbox semplice basata su distanza centro-centro
                                bool hitX = p.x > alieni[r, c].x - 15 && p.x < alieni[r, c].x + 15;
                                bool hitY = p.y > alieni[r, c].y - 10 && p.y < alieni[r, c].y + 10;

                                if (hitX && hitY)
                                {
                                    // Elimina l'alieno e il proiettile
                                    Alieno a = alieni[r, c];
                                    a.vivo = false;
                                    alieni[r, c] = a;
                                    p.attivo = false;

                                    // Punti in base al tipo di alieno
                                    if (a.tipo == 2) giocatore.punti += 30;
                                    else if (a.tipo == 1) giocatore.punti += 20;
                                    else giocatore.punti += 10;

                                    // La difficoltà aumenta: gli alieni accelerano e sparano più spesso
                                    stato.velNemici = Math.Min(stato.velNemici + 2f, 150f);
                                    stato.intervSparoNemici = Math.Max(0.2f, stato.intervSparoNemici - 0.03f);

                                    colpito = true;
                                    break;
                                }
                            }
                            if (colpito) break;
                        }
                    }
                    else
                    {
                        // Proiettile nemico contro il giocatore
                        bool hitX = p.x > giocatore.x - 20 && p.x < giocatore.x + 20;
                        bool hitY = p.y > giocatore.y - 10 && p.y < giocatore.y + 10;

                        if (hitX && hitY)
                        {
                            p.attivo = false;
                            giocatore.vite--;

                            if (giocatore.vite <= 0)
                            {
                                // Nessuna vita rimasta: game over
                                giocatore.vivo = false;
                                stato.Sconfitta = true;
                            }
                            else
                            {
                                // Il giocatore rinasce al centro (vite rimanenti)
                                respawnPlayer = true;
                            }
                        }
                    }

                    // Proiettile (giocatore o nemico) contro le barriere
                    if (p.attivo)
                    {
                        for (int b = 0; b < 4; b++)
                        {
                            if (!barriere[b].viva) continue;

                            bool hitX = p.x > barriere[b].x - 30 && p.x < barriere[b].x + 30;
                            bool hitY = p.y > barriere[b].y - 15 && p.y < barriere[b].y + 15;

                            if (hitX && hitY)
                            {
                                p.attivo = false;
                                Barriera bar = barriere[b];
                                bar.colpiRetti++;

                                // Distruggi la barriera se ha ricevuto abbastanza colpi
                                if (bar.colpiRetti >= colpiPerDistruggerBarriera)
                                    bar.viva = false;
                                barriere[b] = bar;
                                break;
                            }
                        }
                    }
                    proiettili[i] = p;
                }

                // Rimuovi dalla lista tutti i proiettili non più attivi
                proiettili.RemoveAll(p => !p.attivo);

                // Respawn giocatore dopo aver perso una vita
                if (respawnPlayer)
                {
                    giocatore.x = larghezza / 2f; // Riporta al centro
                    proiettili.Clear();            // Pulisce i proiettili per evitare colpi istantanei
                    respawnPlayer = false;
                }

                // Controllo vittoria
                // Il giocatore vince se non c'è più nessun alieno vivo
                bool qualcunoVivo = false;
                for (int r = 0; r < righeAlieni && !qualcunoVivo; r++)
                    for (int c = 0; c < colAlieni && !qualcunoVivo; c++)
                        if (alieni[r, c].vivo)
                            qualcunoVivo = true;

                if (!qualcunoVivo)
                    stato.vinto = true;

                // Transizione alle schermate di fine partita e aggiornamento record
                if (stato.Sconfitta)
                {
                    if (giocatore.punti > record) record = giocatore.punti;
                    schermataCorrente = GameScreen.Sconfitta;
                    continue;
                }
                if (stato.vinto)
                {
                    if (giocatore.punti > record) record = giocatore.punti;
                    schermataCorrente = GameScreen.Vittoria;
                    continue;
                }
                finestra.Clear(Color.Black);

                if (sfondoSprite != null)
                    finestra.Draw(sfondoSprite);

                // Disegna le barriere con la texture corrispondente al livello di danno
                for (int i = 0; i < 4; i++)
                {
                    if (!barriere[i].viva) continue;

                    // Indice immagine: 0 = integra, 1-2 = danneggiate, 3 = quasi distrutta
                    int statoImg = Math.Min(barriere[i].colpiRetti, 3);

                    if (barriereSprite[statoImg] != null)
                    {
                        barriereSprite[statoImg].Position = new Vector2f(barriere[i].x - 30, barriere[i].y - 15);
                        finestra.Draw(barriereSprite[statoImg]);
                    }
                    else
                    {
                        // Fallback: rettangolo giallo con opacità decrescente
                        byte alpha = (byte)(255 - (barriere[i].colpiRetti * 255 / colpiPerDistruggerBarriera));
                        RectangleShape rett = new RectangleShape(new Vector2f(60, 30));
                        rett.FillColor = new Color(255, 220, 0, alpha);
                        rett.Position = new Vector2f(barriere[i].x - 30, barriere[i].y - 15);
                        finestra.Draw(rett);
                    }
                }

                // Disegna gli alieni usando la sprite corretta per il loro tipo
                for (int r = 0; r < righeAlieni; r++)
                {
                    for (int c = 0; c < colAlieni; c++)
                    {
                        if (!alieni[r, c].vivo) continue;
                        int tipo = alieni[r, c].tipo;

                        if (alieniSprite[tipo] != null)
                        {
                            alieniSprite[tipo].Position = new Vector2f(alieni[r, c].x - 15, alieni[r, c].y - 10);
                            finestra.Draw(alieniSprite[tipo]);
                        }
                        else
                        {
                            // Fallback: rettangolo verde se la texture non è disponibile
                            RectangleShape rett = new RectangleShape(new Vector2f(30, 20));
                            rett.FillColor = Color.Green;
                            rett.Position = new Vector2f(alieni[r, c].x - 15, alieni[r, c].y - 10);
                            finestra.Draw(rett);
                        }
                    }
                }

                // Disegna la navicella del giocatore centrata su giocatore.x
                if (navicellaSp != null)
                {
                    navicellaSp.Position = new Vector2f(giocatore.x - 20, giocatore.y - 28);
                    finestra.Draw(navicellaSp);
                }
                else
                {
                    // Fallback: due rettangoli bianchi (base + canna)
                    RectangleShape baseCannone = new RectangleShape(new Vector2f(40, 16));
                    baseCannone.FillColor = Color.White;
                    baseCannone.Position = new Vector2f(giocatore.x - 20, giocatore.y - 8);
                    finestra.Draw(baseCannone);

                    RectangleShape canna = new RectangleShape(new Vector2f(10, 20));
                    canna.FillColor = Color.White;
                    canna.Position = new Vector2f(giocatore.x - 5, giocatore.y - 28);
                    finestra.Draw(canna);
                }

                // Disegna i proiettili attivi con colori diversi per giocatore e nemici
                foreach (Proiettile p in proiettili)
                {
                    if (p.daNemico)
                    {
                        rettProiettileNemico.Position = new Vector2f(p.x - 2, p.y);
                        finestra.Draw(rettProiettileNemico);
                    }
                    else
                    {
                        rettProiettileGiocatore.Position = new Vector2f(p.x - 2, p.y);
                        finestra.Draw(rettProiettileGiocatore);
                    }
                }

                DisegnaBarra(finestra);
                finestra.Display();
            }
        }

        // Carica tutte le texture da file; se un file manca, il gioco usa i fallback grafici
        static void CaricaTexture()
        {
            if (File.Exists("Sfondo800x600.png"))       //sfondo schermo
            {
                sfondoTex = new Texture("Sfondo800x600.png");
                sfondoSprite = new Sprite(sfondoTex);
            }

            // Cerca il font prima nella cartella corrente, poi nei font di sistema
            string fontPath = "arial.ttf";
            if (!File.Exists(fontPath))
            {
                fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
            }

            if (File.Exists(fontPath))
            {
                font = new Font(fontPath);
            }

            // Texture alieni: tipo 0 = 10pt, tipo 1 = 20pt, tipo 2 = 30pt
            string[] nomiFile = { "SpaceInvadersNem6.PNG", "SpaceInvadersNem7.PNG", "SpaceInvadersNem8.PNG" };

            for (int i = 0; i < 3; i++)
            {
                if (File.Exists(nomiFile[i]))
                {
                    alieniTex[i] = new Texture(nomiFile[i]);
                    alieniSprite[i] = new Sprite(alieniTex[i]);

                    // Scala la texture alla dimensione di gioco (30x20 px)
                    var size = alieniTex[i].Size;
                    alieniSprite[i].Scale = new Vector2f(30f / size.X, 20f / size.Y);
                }
            }

            // Texture navicella giocatore, scalata a 40x36 px
            if (File.Exists("NavicellaGiocatore.png"))
            {
                navicellaTex = new Texture("NavicellaGiocatore.png");
                navicellaSp = new Sprite(navicellaTex);
                var size = navicellaTex.Size;
                navicellaSp.Scale = new Vector2f(40f / size.X, 36f / size.Y);
            }

            // Texture barriere: 4 immagini per i 4 livelli di danno (0 colpi → 3 colpi)
            string[] nomiBarriere = { "Barriera1.png", "Barriera2.png", "Barriera3.png", "Barriera4.png" };

            for (int i = 0; i < 4; i++)
            {
                if (File.Exists(nomiBarriere[i]))
                {
                    barriereTex[i] = new Texture(nomiBarriere[i]);
                    barriereSprite[i] = new Sprite(barriereTex[i]);

                    // Scala la texture alla dimensione della barriera (60x30 px)
                    var size = barriereTex[i].Size;
                    barriereSprite[i].Scale = new Vector2f(60f / size.X, 30f / size.Y);
                }
            }
        }

        // Inizializza (o reimposta) tutti gli oggetti di gioco ai valori di partenza
        static void InizializzaGioco()
        {
            // Posiziona il giocatore al centro in basso
            giocatore.x = larghezza / 2f;
            giocatore.y = altezza - 50f;
            giocatore.vel = 300f;
            giocatore.vite = viteMassime;
            giocatore.punti = 0;
            giocatore.vivo = true;

            // Dispone gli alieni in griglia: riga 0 = tipo 2 (alto valore), righe 1-2 = tipo 1, righe 3-4 = tipo 0
            for (int r = 0; r < righeAlieni; r++)
                for (int c = 0; c < colAlieni; c++)
                {
                    alieni[r, c].x = 80 + c * 55f;  // Spaziatura orizzontale di 55px
                    alieni[r, c].y = 60 + r * 50f;  // Spaziatura verticale di 50px
                    alieni[r, c].vivo = true;

                    if (r == 0) alieni[r, c].tipo = 2;       // Riga superiore: 30 punti
                    else if (r <= 2) alieni[r, c].tipo = 1;  // Righe centrali: 20 punti
                    else alieni[r, c].tipo = 0;              // Righe inferiori: 10 punti
                }

            // Posiziona 4 barriere equidistanti sopra il giocatore
            for (int i = 0; i < 4; i++)
            {
                barriere[i].x = 130 + i * 180f;
                barriere[i].y = altezza - 150f;
                barriere[i].colpiRetti = 0;
                barriere[i].viva = true;
            }

            // Parametri di difficoltà iniziali
            stato.dir = 1;                      // Gli alieni partono muovendosi verso destra
            stato.velNemici = 40f;
            stato.intervSparoNemici = 1.2f;
            stato.velProiettileNemico = 280f;
            stato.Sconfitta = false;
            stato.vinto = false;

            proiettili.Clear();
        }

        // Disegna la HUD in alto: quadratini per le vite e punteggio corrente
        static void DisegnaBarra(RenderWindow finestra)
        {
            const float quadLato = 22f;    // Lato del quadratino vita
            const float quadSpazio = 6f;   // Spazio tra i quadratini
            const float hudH = 40f;        // Altezza della barra HUD

            // Sfondo semitrasparente della barra
            RectangleShape hudBg = new RectangleShape(new Vector2f(larghezza, hudH));
            hudBg.FillColor = new Color(0, 0, 0, 190);
            hudBg.Position = new Vector2f(0, 0);
            finestra.Draw(hudBg);

            // Linea di separazione sottile tra HUD e area di gioco
            RectangleShape linea = new RectangleShape(new Vector2f(larghezza, 1f));
            linea.FillColor = new Color(255, 255, 255, 50);
            linea.Position = new Vector2f(0, hudH);
            finestra.Draw(linea);

            // Punteggio in giallo in alto a destra
            if (font != null)
            {
                Text testoPunti = new Text("PUNTI: " + giocatore.punti, font, 22);
                testoPunti.FillColor = Color.Yellow;
                testoPunti.Position = new Vector2f(larghezza - 200, (hudH - 22) / 2f);
                finestra.Draw(testoPunti);
            }

            float quadY = (hudH - quadLato) / 2f;
            float startX = 10f;

            // Disegna un quadratino per ogni vita massima: verde = attiva, rosso scuro = persa
            for (int i = 0; i < viteMassime; i++)
            {
                float qx = startX + i * (quadLato + quadSpazio);
                bool attiva = i < giocatore.vite;

                // Bordo leggermente più grande del quadratino interno per effetto outline
                RectangleShape bordo = new RectangleShape(new Vector2f(quadLato + 2, quadLato + 2));
                bordo.FillColor = attiva ? new Color(100, 255, 130) : new Color(160, 40, 40);
                bordo.Position = new Vector2f(qx - 1, quadY - 1);
                finestra.Draw(bordo);

                RectangleShape quad = new RectangleShape(new Vector2f(quadLato, quadLato));
                quad.FillColor = attiva ? new Color(50, 220, 80) : new Color(120, 20, 20);
                quad.Position = new Vector2f(qx, quadY);
                finestra.Draw(quad);
            }
        }
    }
}