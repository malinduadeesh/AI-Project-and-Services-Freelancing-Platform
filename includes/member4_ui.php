<?php
/** Shared presentation helpers for Member 4's payment, review and dispute screens. */

function member4_escape(string $value): string
{
    return htmlspecialchars($value, ENT_QUOTES, 'UTF-8');
}

function member4_render_page(string $role, string $active, string $title, string $subtitle, string $content): void
{
    $roleKey = strtolower($role);
    $scriptPath = str_replace('\\', '/', $_SERVER['SCRIPT_NAME'] ?? '/');
    $basePath = rtrim(dirname(dirname($scriptPath)), '/');
    $homePath = $basePath . '/public/index.php';
    $stylePath = $basePath . '/public/assets/member4.css';
    $scriptAssetPath = $basePath . '/public/assets/member4.js';
    $navigation = [
        'Freelancer' => [
            ['Dashboard', '#', '▦'], ['Find Projects', '#', '⌕'], ['My Proposals', '#', '▤'],
            ['My Assignments', '#', '◫'], ['My Skills & Services', '#', '✦'],
            ['Payments', 'payments/freelancer.php', '$'],
            ['Reviews', 'reviews/freelancer.php', '☆'], ['Profile', '#', '♙'],
        ],
        'Client' => [
            ['Dashboard', '#', '▦'], ['Post Project', '#', '+'], ['My Projects', '#', '▣'],
            ['Proposals Received', '#', '▤'], ['Assignments', '#', '◫'],
            ['Payments', 'payments/client.php', '$'],
            ['Reviews', 'reviews/client.php', '☆'], ['Profile', '#', '♙'],
        ],
        'Administrator' => [
            ['Dashboard', '#', '▦'], ['Users', '#', '♙'], ['AI Skills', '#', '✦'],
            ['AI Services', '#', '◆'], ['Projects', '#', '▣'],
            ['Disputes', 'admin/disputes.php', '⚑'],
        ],
    ];

    $items = $navigation[$role] ?? $navigation['Freelancer'];
    $roleClass = 'role-' . $roleKey;
    ?>
    <!doctype html>
    <html lang="en">
    <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <meta name="theme-color" content="#f4f6fb">
        <title><?= member4_escape($title) ?> · SkillForgeAI</title>
        <link rel="stylesheet" href="<?= member4_escape($stylePath) ?>">
        <script src="<?= member4_escape($scriptAssetPath) ?>" defer></script>
    </head>
    <body class="<?= member4_escape($roleClass) ?>">
        <header class="topbar">
            <a class="brand" href="<?= member4_escape($homePath) ?>" aria-label="SkillForgeAI home">
                <span>SkillForge</span><b>AI</b>
            </a>
            <div class="account-tools">
                <span class="demo-label">Demo account</span>
                <span class="role-pill"><?= member4_escape($role) ?></span>
                <a class="sign-out" href="<?= member4_escape($homePath) ?>">Exit demo</a>
            </div>
        </header>

        <div class="app-shell">
            <aside class="sidebar" aria-label="<?= member4_escape($role) ?> navigation">
                <p class="workspace-label"><?= member4_escape($role) ?> workspace</p>
                <nav>
                    <?php foreach ($items as [$label, $href, $icon]): ?>
                        <a class="nav-link<?= $label === $active ? ' is-active' : '' ?>" href="<?= member4_escape($href === '#' ? '#' : $basePath . '/' . $href) ?>"<?= $label === $active ? ' aria-current="page"' : '' ?>>
                            <span class="nav-icon" aria-hidden="true"><?= member4_escape($icon) ?></span>
                            <span><?= member4_escape($label) ?></span>
                        </a>
                    <?php endforeach; ?>
                </nav>
            </aside>

            <main class="main-content">
                <div class="page-heading">
                    <div>
                        <p class="eyebrow"><?= member4_escape($role) ?> workspace</p>
                        <h1><?= member4_escape($title) ?></h1>
                        <p class="page-subtitle"><?= member4_escape($subtitle) ?></p>
                    </div>
                    <span class="sample-chip"><span aria-hidden="true"></span> Sample data</span>
                </div>
                <?= $content ?>
                <footer class="page-footer">SkillForge AI <span>•</span> UI prototype <span>•</span> Sample data only <span>•</span> No live account or payment processing</footer>
            </main>
        </div>
    </body>
    </html>
    <?php
}
