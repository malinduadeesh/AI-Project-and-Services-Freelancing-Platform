<?php
require_once __DIR__ . '/../includes/member4_ui.php';

// Display-only fixture rows. Member 5 owns persistence and the dispute endpoint.
$cases = [
    ['101', 'Product Image Classification', 'Timeline clarification', 'Open'],
];

ob_start();
?>
<section class="panel table-panel" aria-label="Administrator dispute cases">
    <div class="table-scroll">
        <table>
            <thead><tr><th scope="col">Case</th><th scope="col">Project</th><th scope="col">Issue</th><th scope="col">Status</th><th scope="col">Action</th></tr></thead>
            <tbody>
            <?php foreach ($cases as [$caseId, $project, $issue, $status]): ?>
                <tr class="dispute-row" data-case-id="<?= member4_escape($caseId) ?>">
                    <td data-label="Case" class="case-cell">#<?= member4_escape($caseId) ?></td>
                    <td data-label="Project" class="project-cell"><?= member4_escape($project) ?></td>
                    <td data-label="Issue"><?= member4_escape($issue) ?></td>
                    <td data-label="Status"><span class="status status-open"><?= member4_escape($status) ?></span></td>
                    <td data-label="Action"><button class="button-primary resolve-button" type="button" data-case="<?= member4_escape($caseId) ?>">Mark Resolved</button></td>
                </tr>
            <?php endforeach; ?>
            </tbody>
        </table>
    </div>
</section>

<dialog class="resolution-dialog" id="resolution-dialog" aria-labelledby="resolution-title">
    <form method="dialog" id="resolution-form">
        <div class="dialog-heading">
            <div><p class="eyebrow">Case <span id="dialog-case-number">#101</span></p><h2 id="resolution-title">Resolve dispute</h2></div>
            <button class="icon-button" type="submit" value="cancel" formnovalidate aria-label="Close dialog">×</button>
        </div>
        <p class="dialog-copy">Add the resolution note that will be saved with the case.</p>
        <label class="field-label" for="resolution-note">Resolution note</label>
        <textarea id="resolution-note" name="resolution" rows="4" maxlength="1000" required placeholder="Summarize the agreed outcome..."></textarea>
        <p class="field-hint">Up to 1,000 characters.</p>
        <div class="dialog-actions">
            <button class="button-secondary" type="submit" value="cancel" formnovalidate>Cancel</button>
            <button class="button-primary" type="button" id="confirm-resolution">Confirm resolution</button>
        </div>
        <p class="demo-warning">Prototype only: this change is not saved to the database.</p>
    </form>
</dialog>
<?php
$content = ob_get_clean();
member4_render_page('Administrator', 'Disputes', 'Dispute Management', 'Review and resolve marketplace issues', $content);
