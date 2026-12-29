part of 'main.dart';

class SkiPassesPage extends StatefulWidget {
  const SkiPassesPage({
    super.key,
    required this.api,
    required this.name,
    required this.onLogout,
  });
  final SkiHubApi api;
  final String name;
  final VoidCallback? onLogout;

  @override
  State<SkiPassesPage> createState() => _SkiPassesPageState();
}

class _SkiPassesPageState extends State<SkiPassesPage> {
  List<Map<String, dynamic>> _types = [];
  List<Map<String, dynamic>> _resorts = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    if (!mounted) return;
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final responses = await Future.wait([
        widget.api._request('GET', '/api/ski-passes/types'),
        widget.api._request('GET', '/api/ski-passes/resorts'),
      ]);
      if (!mounted) return;
      setState(() {
        _types = (responses[0]['items'] as List).cast<Map<String, dynamic>>();
        _resorts = (responses[1]['items'] as List).cast<Map<String, dynamic>>();
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _editType([Map<String, dynamic>? type]) async {
    if (_resorts.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text(
            'Prvo dodajte skijalište kroz Rentanje → Inventar opreme → Dodaj poslovnicu.',
          ),
        ),
      );
      return;
    }
    final values = await showDialog<Map<String, dynamic>>(
      context: context,
      builder: (_) => SkiPassTypeDialog(resorts: _resorts, type: type),
    );
    if (values == null || !mounted) return;
    try {
      final isNew = type == null;
      await widget.api._request(
        isNew ? 'POST' : 'PUT',
        isNew ? '/api/ski-passes/types' : '/api/ski-passes/types/${type['id']}',
        body: values,
      );
      await _load();
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(
              isNew
                  ? 'Vrsta ski-karte je dodana.'
                  : 'Vrsta ski-karte je ažurirana.',
            ),
          ),
        );
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
      }
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: const Text('Ski-karte'),
      actions: [
        const ThemeToggleButton(),
        Center(child: Text(widget.name)),
        const SizedBox(width: 16),
        IconButton(
          tooltip: 'Osvježi',
          onPressed: _loading ? null : _load,
          icon: const Icon(Icons.refresh),
        ),
        TextButton.icon(
          onPressed: widget.onLogout,
          icon: const Icon(Icons.logout),
          label: const Text('Odjavi se'),
        ),
        const SizedBox(width: 16),
      ],
    ),
    body: Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  'Vrste ski-karata i cijene',
                  style: Theme.of(context).textTheme.headlineSmall,
                ),
              ),
              FilledButton.icon(
                onPressed: _loading ? null : () => _editType(),
                icon: const Icon(Icons.add),
                label: const Text('Dodaj vrstu karte'),
              ),
              const SizedBox(width: 10),
              OutlinedButton.icon(
                onPressed: _loading
                    ? null
                    : () => Navigator.push(
                        context,
                        MaterialPageRoute<void>(
                          builder: (_) => SkiPassReservationsPage(
                            api: widget.api,
                            name: widget.name,
                            onLogout: widget.onLogout,
                          ),
                        ),
                      ),
                icon: const Icon(Icons.event_available_outlined),
                label: const Text('Rezervacije'),
              ),
            ],
          ),
          const SizedBox(height: 16),
          const Card(
            child: ListTile(
              leading: Icon(Icons.info_outline),
              title: Text(
                'Kapacitet rezervacija: 250 karata po skijalištu dnevno',
              ),
              subtitle: Text(
                'Kapacitet će se provjeravati i zauzimati pri izradi rezervacije.',
              ),
            ),
          ),
          if (_error != null)
            Padding(
              padding: const EdgeInsets.only(top: 12),
              child: Text(
                _error!,
                style: TextStyle(color: Theme.of(context).colorScheme.error),
              ),
            ),
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : _types.isEmpty
                ? const Center(
                    child: Text(
                      'Nema vrsta ski-karata. Dodajte prvu vrstu i cijenu.',
                    ),
                  )
                : ListView.separated(
                    itemCount: _types.length,
                    separatorBuilder: (_, _) => const Divider(height: 1),
                    itemBuilder: (context, index) {
                      final type = _types[index];
                      final audience = type['isChild'] == true
                          ? 'Dječija'
                          : 'Odrasla';
                      final days = type['durationDays'] as int;
                      return ListTile(
                        leading: const Icon(Icons.confirmation_number_outlined),
                        title: Text('${type['name']} · ${type['resort']}'),
                        subtitle: Text(
                          '$audience · $days ${days == 1 ? 'dan' : 'dana'} · ${type['price']} EUR · ${type['isActive'] == true ? 'Aktivna' : 'Neaktivna'}',
                        ),
                        trailing: IconButton(
                          tooltip: 'Uredi vrstu karte',
                          onPressed: () => _editType(type),
                          icon: const Icon(Icons.edit_outlined),
                        ),
                      );
                    },
                  ),
          ),
        ],
      ),
    ),
  );
}

class SkiPassReservationsPage extends StatefulWidget {
  const SkiPassReservationsPage({
    super.key,
    required this.api,
    required this.name,
    required this.onLogout,
  });
  final SkiHubApi api;
  final String name;
  final VoidCallback? onLogout;

  @override
  State<SkiPassReservationsPage> createState() =>
      _SkiPassReservationsPageState();
}

class _SkiPassReservationsPageState extends State<SkiPassReservationsPage> {
  List<Map<String, dynamic>> _reservations = [];
  int _page = 1, _total = 0;
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    if (!mounted) return;
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final data = await widget.api._request(
        'GET',
        '/api/ski-passes/reservations?page=$_page&pageSize=20',
      );
      if (!mounted) return;
      setState(() {
        _reservations = (data['items'] as List).cast<Map<String, dynamic>>();
        _total = data['totalCount'] as int;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _create() async {
    try {
      final data = await widget.api._request('GET', '/api/ski-passes/types');
      final types = (data['items'] as List).cast<Map<String, dynamic>>();
      if (types.isEmpty) {
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(content: Text('Prvo dodajte aktivnu vrstu karte.')),
          );
        }
        return;
      }
      if (!mounted) return;
      final values = await showDialog<Map<String, dynamic>>(
        context: context,
        builder: (_) => SkiPassReservationDialog(api: widget.api, types: types),
      );
      if (values == null || !mounted) return;
      final created = await widget.api._request(
        'POST',
        '/api/ski-passes/reservations/admin',
        body: values,
      );
      final qrCodes = (created['qrCodes'] as List? ?? const []).cast<String>();
      _page = 1;
      await _load();
      if (mounted) {
        if (qrCodes.isNotEmpty) {
          await showDialog<void>(
            context: context,
            builder: (_) => AlertDialog(
              title: const Text('Rezervacija je kreirana'),
              content: SizedBox(
                width: 640,
                height: 440,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      '${qrCodes.length} zasebnih potvrda je izdato. Sačuvajte kodove; API ih ponovo ne prikazuje.',
                    ),
                    const SizedBox(height: 12),
                    Expanded(
                      child: ListView.separated(
                        itemCount: qrCodes.length,
                        separatorBuilder: (_, _) => const Divider(height: 16),
                        itemBuilder: (_, index) => SelectableText(
                          '${index + 1}. ${qrCodes[index]}',
                        ),
                      ),
                    ),
                  ],
                ),
              ),
              actions: [
                FilledButton(
                  onPressed: () => Navigator.pop(context),
                  child: const Text('Zatvori'),
                ),
              ],
            ),
          );
        } else {
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(content: Text('Rezervacija ski-karte je kreirana.')),
          );
        }
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
      }
    }
  }

  Future<void> _cancel(Map<String, dynamic> reservation) async {
    try {
      await widget.api._request(
        'PUT',
        '/api/ski-passes/reservations/${reservation['id']}/cancel',
      );
      await _load();
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
      }
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: const Text('Rezervacije ski-karata'),
      actions: [
        const ThemeToggleButton(),
        Center(child: Text(widget.name)),
        const SizedBox(width: 16),
        IconButton(
          tooltip: 'Osvježi',
          onPressed: _loading ? null : _load,
          icon: const Icon(Icons.refresh),
        ),
        TextButton.icon(
          onPressed: widget.onLogout,
          icon: const Icon(Icons.logout),
          label: const Text('Odjavi se'),
        ),
        const SizedBox(width: 16),
      ],
    ),
    body: Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  'Kapacitet: najviše 250 karata po skijalištu dnevno',
                  style: Theme.of(context).textTheme.titleLarge,
                ),
              ),
              FilledButton.icon(
                onPressed: _loading ? null : _create,
                icon: const Icon(Icons.add),
                label: const Text('Nova rezervacija'),
              ),
            ],
          ),
          if (_error != null)
            Padding(
              padding: const EdgeInsets.all(12),
              child: Text(
                _error!,
                style: TextStyle(color: Theme.of(context).colorScheme.error),
              ),
            ),
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : _reservations.isEmpty
                ? const Center(child: Text('Nema rezervacija ski-karata.'))
                : ListView.separated(
                    itemCount: _reservations.length,
                    separatorBuilder: (_, _) => const Divider(height: 1),
                    itemBuilder: (context, index) {
                      final item = _reservations[index];
                      final active = item['status'] == 1;
                      return ListTile(
                        leading: Icon(
                          active
                              ? Icons.confirmation_number_outlined
                              : Icons.block_outlined,
                        ),
                        title: Text(
                          '${item['type']} · ${item['quantity']} karata · ${item['customer']}',
                        ),
                        subtitle: Text(
                          '${item['resort']} · ${item['startDate']} – ${item['endDate']} · ${item['total']} EUR · ${active ? 'Rezervisano' : 'Otkazano'}',
                        ),
                        trailing: active
                            ? OutlinedButton(
                                onPressed: () => _cancel(item),
                                child: const Text('Otkaži'),
                              )
                            : null,
                      );
                    },
                  ),
          ),
          Row(
            mainAxisAlignment: MainAxisAlignment.end,
            children: [
              Text('Ukupno: $_total'),
              IconButton(
                tooltip: 'Prethodna stranica',
                onPressed: !_loading && _page > 1
                    ? () {
                        setState(() => _page--);
                        _load();
                      }
                    : null,
                icon: const Icon(Icons.chevron_left),
              ),
              Text('$_page'),
              IconButton(
                tooltip: 'Sljedeća stranica',
                onPressed: !_loading && _page * 20 < _total
                    ? () {
                        setState(() => _page++);
                        _load();
                      }
                    : null,
                icon: const Icon(Icons.chevron_right),
              ),
            ],
          ),
        ],
      ),
    ),
  );
}

class SkiPassReservationDialog extends StatefulWidget {
  const SkiPassReservationDialog({
    super.key,
    required this.api,
    required this.types,
  });
  final SkiHubApi api;
  final List<Map<String, dynamic>> types;

  @override
  State<SkiPassReservationDialog> createState() =>
      _SkiPassReservationDialogState();
}

class _SkiPassReservationDialogState extends State<SkiPassReservationDialog> {
  final _form = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _quantity = TextEditingController(text: '1');
  int? _typeId;
  DateTime _date = DateTime.now();
  int? _available;
  bool _checkingAvailability = false;
  String? _availabilityError;
  int _availabilityRequest = 0;

  @override
  void initState() {
    super.initState();
    _typeId = widget.types.first['id'] as int;
    _date = DateTime(_date.year, _date.month, _date.day);
    _loadAvailability();
  }

  Future<void> _loadAvailability() async {
    final typeId = _typeId;
    if (typeId == null) return;
    final requestId = ++_availabilityRequest;
    setState(() {
      _checkingAvailability = true;
      _availabilityError = null;
    });
    final date =
        '${_date.year.toString().padLeft(4, '0')}-${_date.month.toString().padLeft(2, '0')}-${_date.day.toString().padLeft(2, '0')}';
    try {
      final data = await widget.api._request(
        'GET',
        Uri(
          path: '/api/ski-passes/availability',
          queryParameters: {'typeId': '$typeId', 'startDate': date},
        ).toString(),
      );
      if (!mounted || requestId != _availabilityRequest) return;
      final days = (data['items'] as List).cast<Map<String, dynamic>>();
      setState(() {
        _available = days
            .map((day) => day['available'] as int)
            .fold<int>(250, (min, available) => available < min ? available : min);
      });
    } on ApiException catch (e) {
      if (mounted && requestId == _availabilityRequest) {
        setState(() {
          _available = null;
          _availabilityError = e.message;
        });
      }
    } finally {
      if (mounted && requestId == _availabilityRequest) {
        setState(() => _checkingAvailability = false);
      }
    }
  }

  @override
  void dispose() {
    _email.dispose();
    _quantity.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: const Text('Nova rezervacija ski-karte'),
    content: SizedBox(
      width: 520,
      child: Form(
        key: _form,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextFormField(
              controller: _email,
              decoration: const InputDecoration(labelText: 'E-mail kupca'),
              keyboardType: TextInputType.emailAddress,
              validator: (value) => value == null ||
                      !RegExp(r'^[^\s@]+@[^\s@]+\.[^\s@]+$')
                          .hasMatch(value.trim())
                  ? 'Unesite ispravnu e-mail adresu.'
                  : null,
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<int>(
              initialValue: _typeId,
              decoration: const InputDecoration(labelText: 'Vrsta karte'),
              items: widget.types
                  .where((type) => type['isActive'] == true)
                  .map(
                    (type) => DropdownMenuItem<int>(
                      value: type['id'] as int,
                      child: Text(
                        '${type['resort']} · ${type['name']} · ${type['price']} EUR',
                      ),
                    ),
                  )
                  .toList(),
              onChanged: (value) {
                setState(() => _typeId = value);
                _loadAvailability();
              },
              validator: (value) => value == null ? 'Odaberite kartu.' : null,
            ),
            const SizedBox(height: 12),
            ListTile(
              contentPadding: EdgeInsets.zero,
              title: const Text('Početni datum'),
              subtitle: Text(
                '${_date.year.toString().padLeft(4, '0')}-${_date.month.toString().padLeft(2, '0')}-${_date.day.toString().padLeft(2, '0')}',
              ),
              trailing: IconButton(
                tooltip: 'Odaberi datum',
                icon: const Icon(Icons.calendar_month_outlined),
                onPressed: () async {
                  final today = DateTime.now();
                  final picked = await showDatePicker(
                    context: context,
                    initialDate: _date,
                    firstDate: DateTime(today.year, today.month, today.day),
                    lastDate: DateTime(today.year + 2),
                  );
                  if (picked != null) {
                    setState(() => _date = picked);
                    _loadAvailability();
                  }
                },
              ),
            ),
            Align(
              alignment: Alignment.centerLeft,
              child: Text(
                _checkingAvailability
                    ? 'Provjeravam dnevni kapacitet…'
                    : _availabilityError != null
                    ? 'Kapacitet nije provjeren: $_availabilityError'
                    : 'Dostupno za cijelo trajanje: ${_available ?? '—'} karata',
                style: Theme.of(context).textTheme.bodySmall,
              ),
            ),
            const SizedBox(height: 8),
            TextFormField(
              controller: _quantity,
              decoration: const InputDecoration(labelText: 'Broj karata'),
              keyboardType: TextInputType.number,
              validator: (value) {
                final quantity = int.tryParse(value?.trim() ?? '');
                return quantity == null || quantity < 1 || quantity > 250
                    ? 'Unesite količinu od 1 do 250.'
                    : null;
              },
            ),
          ],
        ),
      ),
    ),
    actions: [
      TextButton(
        onPressed: () => Navigator.pop(context),
        child: const Text('Odustani'),
      ),
      FilledButton(
        onPressed: () {
          if (!_form.currentState!.validate()) return;
          Navigator.pop(context, {
            'customerEmail': _email.text.trim(),
            'typeId': _typeId,
            'startDate':
                '${_date.year.toString().padLeft(4, '0')}-${_date.month.toString().padLeft(2, '0')}-${_date.day.toString().padLeft(2, '0')}',
            'quantity': int.parse(_quantity.text.trim()),
          });
        },
        child: const Text('Rezerviši'),
      ),
    ],
  );
}

class SkiPassTypeDialog extends StatefulWidget {
  const SkiPassTypeDialog({super.key, required this.resorts, this.type});
  final List<Map<String, dynamic>> resorts;
  final Map<String, dynamic>? type;

  @override
  State<SkiPassTypeDialog> createState() => _SkiPassTypeDialogState();
}

class _SkiPassTypeDialogState extends State<SkiPassTypeDialog> {
  final _form = GlobalKey<FormState>();
  final _name = TextEditingController();
  final _days = TextEditingController();
  final _price = TextEditingController();
  int? _resortId;
  bool _isChild = false;
  bool _isActive = true;

  @override
  void initState() {
    super.initState();
    final type = widget.type;
    _resortId = type?['resortId'] as int? ?? widget.resorts.first['id'] as int;
    _name.text = type?['name'] as String? ?? '';
    _days.text = '${type?['durationDays'] ?? 1}';
    _price.text = '${type?['price'] ?? ''}';
    _isChild = type?['isChild'] as bool? ?? false;
    _isActive = type?['isActive'] as bool? ?? true;
  }

  @override
  void dispose() {
    _name.dispose();
    _days.dispose();
    _price.dispose();
    super.dispose();
  }

  void _save() {
    if (!_form.currentState!.validate()) return;
    Navigator.pop(context, {
      'resortId': _resortId,
      'name': _name.text.trim(),
      'durationDays': int.parse(_days.text.trim()),
      'price': double.parse(_price.text.trim().replaceAll(',', '.')),
      'isChild': _isChild,
      'isActive': _isActive,
    });
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: Text(
      widget.type == null ? 'Nova vrsta ski-karte' : 'Uredi ski-kartu',
    ),
    content: SizedBox(
      width: 480,
      child: SingleChildScrollView(
        child: Form(
          key: _form,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              DropdownButtonFormField<int>(
                initialValue: _resortId,
                decoration: const InputDecoration(labelText: 'Skijalište'),
                items: widget.resorts
                    .map(
                      (resort) => DropdownMenuItem<int>(
                        value: resort['id'] as int,
                        child: Text(resort['name'] as String),
                      ),
                    )
                    .toList(),
                onChanged: (value) => setState(() => _resortId = value),
                validator: (value) =>
                    value == null ? 'Odaberite skijalište.' : null,
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _name,
                maxLength: 120,
                decoration: const InputDecoration(
                  labelText: 'Naziv (npr. Dnevna, Poludnevna)',
                ),
                validator: (value) => value == null || value.trim().isEmpty
                    ? 'Unesite naziv karte.'
                    : null,
              ),
              TextFormField(
                controller: _days,
                decoration: const InputDecoration(
                  labelText: 'Trajanje u danima',
                ),
                keyboardType: TextInputType.number,
                validator: (value) {
                  final days = int.tryParse(value?.trim() ?? '');
                  return days == null || days < 1 || days > 14
                      ? 'Unesite trajanje od 1 do 14 dana.'
                      : null;
                },
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _price,
                decoration: const InputDecoration(labelText: 'Cijena (EUR)'),
                keyboardType: const TextInputType.numberWithOptions(
                  decimal: true,
                ),
                validator: (value) =>
                    value == null ||
                        !RegExp(r'^\d{1,16}([.,]\d{1,2})?$')
                            .hasMatch(value.trim())
                    ? 'Unesite cijenu s najviše dvije decimale.'
                    : null,
              ),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: const Text('Dječija karta'),
                value: _isChild,
                onChanged: (value) => setState(() => _isChild = value),
              ),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: const Text('Aktivna za rezervaciju'),
                value: _isActive,
                onChanged: (value) => setState(() => _isActive = value),
              ),
            ],
          ),
        ),
      ),
    ),
    actions: [
      TextButton(
        onPressed: () => Navigator.pop(context),
        child: const Text('Odustani'),
      ),
      FilledButton(onPressed: _save, child: const Text('Sačuvaj')),
    ],
  );
}
