part of 'main.dart';

class RentalsPage extends StatefulWidget {
  const RentalsPage({
    super.key,
    required this.api,
    required this.name,
    required this.onLogout,
  });
  final SkiHubApi api;
  final String name;
  final VoidCallback? onLogout;
  @override
  State<RentalsPage> createState() => _RentalsPageState();
}

class _RentalsPageState extends State<RentalsPage> {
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
        '/api/rentals/reservations?page=$_page&pageSize=20',
      );
      if (mounted)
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

  String _statusName(int value) => switch (value) {
    1 => 'Rezervisano',
    2 => 'Izdato',
    3 => 'Vraćeno',
    4 => 'Otkazano',
    _ => 'Nepoznat status',
  };

  Future<void> _status(Map<String, dynamic> reservation, int value) async {
    try {
      await widget.api._request(
        'PUT',
        '/api/rentals/reservations/${reservation['id']}/status',
        body: {'status': value},
      );
      await _load();
    } on ApiException catch (e) {
      if (mounted)
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: const Text('Rentanje'),
      actions: [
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
    body: _loading
        ? const Center(child: CircularProgressIndicator())
        : _error != null
        ? Center(child: Text(_error!))
        : Column(
            children: [
              Expanded(
                child: _reservations.isEmpty
                    ? const Center(child: Text('Nema rezervacija za najam.'))
                    : ListView.separated(
                        padding: const EdgeInsets.all(24),
                        itemCount: _reservations.length,
                        separatorBuilder: (_, _) => const SizedBox(height: 12),
                        itemBuilder: (context, index) {
                          final r = _reservations[index];
                          final status = r['status'] as int;
                          return Card(
                            child: ListTile(
                              leading: const Icon(Icons.downhill_skiing),
                              title: Text(
                                '${r['product']} · ${r['size']} · ${r['quantity']} kom.',
                              ),
                              subtitle: Text(
                                '${r['customer']} · ${r['shop']} · ${r['startDate']} – ${r['endDate']}\n${_statusName(status)} · ${r['dailyRate']} EUR/dan',
                              ),
                              isThreeLine: true,
                              trailing: Wrap(
                                spacing: 8,
                                children: [
                                  if (status == 1)
                                    OutlinedButton(
                                      onPressed: () => _status(r, 2),
                                      child: const Text('Izdaj'),
                                    ),
                                  if (status == 1)
                                    OutlinedButton(
                                      onPressed: () => _status(r, 4),
                                      child: const Text('Otkaži'),
                                    ),
                                  if (status == 2)
                                    FilledButton.tonal(
                                      onPressed: () => _status(r, 3),
                                      child: const Text('Evidentiraj povrat'),
                                    ),
                                ],
                              ),
                            ),
                          );
                        },
                      ),
              ),
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 4, 16, 12),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.end,
                  children: [
                    Text('Ukupno: $_total'),
                    IconButton(
                      tooltip: 'Prethodna stranica',
                      onPressed: _page > 1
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
                      onPressed: _page * 20 < _total
                          ? () {
                              setState(() => _page++);
                              _load();
                            }
                          : null,
                      icon: const Icon(Icons.chevron_right),
                    ),
                  ],
                ),
              ),
            ],
          ),
  );
}
