(() => {
  'use strict';

  const $ = (id) => document.getElementById(id);
  const statuses = ['Pending', 'In Progress', 'Completed', 'Cancelled'];
  let projects = [];
  let toastTimer;

  function escapeHTML(value) {
    return String(value ?? '').replace(/[&<>"']/g, c => ({
      '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
    })[c]);
  }

  function formatDate(value) {
    if (!value) return 'Not available';
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? 'Not available' :
      date.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' });
  }

  function statusClass(status) {
    return ({
      'Pending': 'status-open',
      'In Progress': 'status-progress',
      'Completed': 'status-completed',
      'Cancelled': 'status-cancelled'
    })[status] || 'status-open';
  }

  function statusMarkup(status) {
    return `<span class="status-badge ${statusClass(status)}">${escapeHTML(status)}</span>`;
  }

  function showToast(message) {
    const toast = $('toast');
    toast.textContent = message;
    toast.classList.add('show');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toast.classList.remove('show'), 2800);
  }

  async function request(url, options = {}) {
    const response = await fetch(url, {
      credentials: 'same-origin',
      headers: { 'X-Requested-With': 'XMLHttpRequest', ...(options.headers || {}) },
      ...options
    });
    const contentType = response.headers.get('content-type') || '';
    const data = contentType.includes('application/json')
      ? await response.json()
      : null;
    if (!response.ok) {
      throw new Error(data?.message || `Request failed (${response.status}).`);
    }
    return data;
  }

  async function loadProjects() {
    projects = await request('/Client/GetProjects');
    renderDashboard();
    renderProjects();
  }

  function switchView(name) {
    ['dashboard', 'projects', 'create', 'details'].forEach(view => {
      $(`${view}View`).classList.toggle('active', view === name);
    });
    document.querySelectorAll('.nav-item[data-view]').forEach(button =>
      button.classList.toggle('active', button.dataset.view === name));
    $('breadcrumbCurrent').textContent = ({
      dashboard: 'Dashboard',
      projects: 'My Projects',
      create: $('projectId').value ? 'Edit Project' : 'Post a Project',
      details: 'Project Details'
    })[name];
    $('sidebar').classList.remove('open');
    if (name === 'dashboard') renderDashboard();
    if (name === 'projects') renderProjects();
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  function projectRow(project) {
    return `<article class="project-row">
      <div class="project-main">
        <div class="project-title">${escapeHTML(project.title)}</div>
        <div class="project-desc">${escapeHTML(project.description)}</div>
      </div>
      <div class="row-date">
        <div class="row-label">POSTED</div>
        <div class="row-value">${formatDate(project.postedDate)}</div>
      </div>
      <div class="row-status">${statusMarkup(project.status)}</div>
      <div class="row-actions">
        <button class="icon-button" data-action="details" data-id="${project.id}" title="View project" aria-label="View project">↗</button>
        <button class="icon-button" data-action="edit" data-id="${project.id}" title="Edit project" aria-label="Edit project">✎</button>
      </div>
    </article>`;
  }

  function emptyState() {
    return `<div class="empty-state">
      <div class="empty-icon">＋</div>
      <h3>No projects found</h3>
      <p>Post your first project to start connecting with AI freelancers.</p>
      <button class="button button-primary" data-action="create">Post a Project <span>→</span></button>
    </div>`;
  }

  function renderDashboard() {
    $('statTotal').textContent = projects.length;
    $('statOpen').textContent = projects.filter(p => p.status === 'Pending').length;
    $('statProgress').textContent = projects.filter(p => p.status === 'In Progress').length;
    $('statCompleted').textContent = projects.filter(p => p.status === 'Completed').length;
    $('navProjectCount').textContent = projects.length;
    const recent = [...projects].sort((a, b) =>
      new Date(b.postedDate) - new Date(a.postedDate)).slice(0, 4);
    $('recentProjects').innerHTML = recent.length
      ? recent.map(projectRow).join('') : emptyState();
  }

  function renderProjects() {
    $('navProjectCount').textContent = projects.length;
    const query = $('projectSearch').value.trim().toLowerCase();
    const status = $('statusFilter').value;
    const filtered = projects.filter(p =>
      (p.title.toLowerCase().includes(query) ||
       (p.description || '').toLowerCase().includes(query)) &&
      (status === 'All' || p.status === status));
    $('allProjects').innerHTML = filtered.length
      ? filtered.map(projectRow).join('') : emptyState();
  }

  function resetForm() {
    $('projectForm').reset();
    $('projectId').value = '';
    $('formError').textContent = '';
    $('formPageTitle').textContent = 'Post a Project';
    $('saveProjectButton').innerHTML = 'Publish Project <span>→</span>';
  }

  function openCreate() {
    resetForm();
    switchView('create');
  }

  function openEdit(id) {
    const project = projects.find(p => p.id === Number(id));
    if (!project) return;
    resetForm();
    $('projectId').value = project.id;
    $('projectTitle').value = project.title;
    $('projectDescription').value = project.description || '';
    $('formPageTitle').textContent = 'Edit Project';
    $('saveProjectButton').innerHTML = 'Save Changes <span>→</span>';
    switchView('create');
  }

  function openDetails(id) {
    const project = projects.find(p => p.id === Number(id));
    if (!project) return;
    $('projectDetails').innerHTML = `<article class="details-card">
      <div class="details-top">
        <div>
          <h2>${escapeHTML(project.title)}</h2>
          <p>Project ID: ${project.id} &nbsp;·&nbsp; Posted ${formatDate(project.postedDate)}</p>
          <div style="margin-top:12px">${statusMarkup(project.status)}</div>
        </div>
        <div class="details-actions">
          <button class="button button-light" data-action="edit" data-id="${project.id}">✎ Edit project</button>
          <button class="button button-primary" data-action="status" data-id="${project.id}">Update status</button>
        </div>
      </div>
      <div class="detail-grid">
        <div class="detail-item"><span>PROJECT STATUS</span><strong>${escapeHTML(project.status)}</strong></div>
        <div class="detail-item"><span>POSTED DATE</span><strong>${formatDate(project.postedDate)}</strong></div>
      </div>
      <div class="description-block"><h3>Project description</h3><p>${escapeHTML(project.description)}</p></div>
    </article>`;
    switchView('details');
  }

  async function handleSubmit(event) {
    event.preventDefault();
    const title = $('projectTitle').value.trim();
    const description = $('projectDescription').value.trim();
    const id = $('projectId').value;
    const error = $('formError');
    error.textContent = '';

    if (!title) return error.textContent = 'Please enter a project title.';
    if (!description) return error.textContent = 'Please enter a project description.';

    const form = new FormData($('projectForm'));
    try {
      await request('/Client/SaveProject', { method: 'POST', body: form });
      await loadProjects();
      showToast(id ? 'Project updated successfully.' : 'Project published successfully.');
      switchView('projects');
    } catch (e) {
      error.textContent = e.message;
    }
  }

  async function updateStatus(id) {
    const project = projects.find(p => p.id === Number(id));
    if (!project) return;
    const next = window.prompt(
      `Choose status: ${statuses.join(' / ')}`,
      project.status);
    if (next === null) return;
    const normalized = statuses.find(s => s.toLowerCase() === next.trim().toLowerCase());
    if (!normalized) return showToast('Choose a valid project status.');

    const form = new FormData();
    form.append('id', id);
    form.append('status', normalized);
    const token = document.querySelector('#projectForm input[name="__RequestVerificationToken"]');
    if (token) form.append('__RequestVerificationToken', token.value);

    try {
      await request('/Client/UpdateProjectStatus', { method: 'POST', body: form });
      await loadProjects();
      openDetails(id);
      showToast('Project status updated.');
    } catch (e) {
      showToast(e.message);
    }
  }

  document.addEventListener('click', event => {
    const nav = event.target.closest('[data-view]');
    if (nav) return switchView(nav.dataset.view);

    const placeholder = event.target.closest('[data-placeholder]');
    if (placeholder) return showToast(`${placeholder.dataset.placeholder} is not connected yet.`);

    const action = event.target.closest('[data-action]');
    if (!action) return;
    const { action: name, id } = action.dataset;
    if (name === 'create') openCreate();
    if (name === 'projects') switchView('projects');
    if (name === 'details') openDetails(id);
    if (name === 'edit') openEdit(id);
    if (name === 'status') updateStatus(id);
  });

  $('projectForm').addEventListener('submit', handleSubmit);
  $('projectSearch').addEventListener('input', renderProjects);
  $('statusFilter').addEventListener('change', renderProjects);
  $('mobileMenu').addEventListener('click', () => $('sidebar').classList.toggle('open'));
  $('todayLabel').textContent = new Date().toLocaleDateString('en-GB', {
    weekday: 'short', day: '2-digit', month: 'short', year: 'numeric'
  });

  loadProjects().catch(error => {
    showToast(error.message || 'Could not load projects from the database.');
    $('recentProjects').innerHTML = `<div class="empty-state"><h3>Could not load projects</h3><p>${escapeHTML(error.message)}</p></div>`;
    $('allProjects').innerHTML = $('recentProjects').innerHTML;
  });
})();
